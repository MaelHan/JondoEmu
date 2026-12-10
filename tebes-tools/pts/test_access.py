"""Exercise pts-access.sh against a temporary host with fake nft/systemd.

The production script is copied with only its two absolute host paths and its
root-UID gate replaced. No command can reach a real service or firewall.
"""
import json
import os
from pathlib import Path
import shlex
import subprocess
import tempfile
import unittest

SCRIPT = Path(__file__).with_name("pts-access.sh")
MOCK = r"""#!/usr/bin/env python3
import json, os, pathlib, re, sys
name = pathlib.Path(sys.argv[0]).name
args = sys.argv[1:]
host = pathlib.Path(os.environ["PTS_FAKE_HOST"])
root = host / "root"
calls = host / "calls.jsonl"
def record(**extra):
    with calls.open("a") as f:
        f.write(json.dumps(dict(command=name, args=args, **extra)) + "\n")
if name == "nft":
    state = host / "nft.rules"
    if args == ["list", "table", "inet", "dofus_pts"]:
        record()
        if not state.exists():
            raise SystemExit(1)
        print(state.read_text(), end="")
        raise SystemExit(0)
    if args[:2] == ["-c", "-f"] or args[:1] == ["-f"]:
        rules = pathlib.Path(args[-1]).read_text()
        opened = bool(re.search(r"^\s*tcp dport \{ 15555, 15556, 16337, 15882 \} accept$", rules, re.M))
        opened = opened or 'ip saddr 10.77.42.0/24 ip daddr' in rules
        prepared = (root / ".access-open.tmp").is_file()
        if (root / "access-mode").exists() and (root / "access-mode").read_text().strip() == "public-tls":
            prepared = prepared and (root / ".public-access-open.tmp").is_file()
        check = args[0] == "-c"
        record(opened=opened, check=check, markers_prepared=prepared)
        failure = os.environ.get("FAIL_NFT", "")
        if failure == "all" or (failure == "check" and check) or (failure == "open-apply" and opened and not check):
            raise SystemExit(1)
        if not check:
            state.write_text(rules)
        raise SystemExit(0)
    raise SystemExit("Unexpected nft arguments: " + repr(args))
if name == "systemctl":
    state = host / "game-running"
    running = state.read_text() == "yes"
    record()
    if args[:2] == ["is-active", "--quiet"]:
        if args[-1] == "nginx.service":
            raise SystemExit(0)
        if args[-1] == "dofus-pts.service":
            raise SystemExit(0 if running else 3)
    if args == ["stop", "dofus-pts.service"]:
        if not os.environ.get("STOP_STAYS_ACTIVE"):
            state.write_text("no")
        raise SystemExit(1 if os.environ.get("STOP_FAIL") else 0)
    if args == ["kill", "--kill-who=all", "--signal=KILL", "dofus-pts.service"]:
        if not os.environ.get("KILL_STAYS_ACTIVE"):
            state.write_text("no")
        raise SystemExit(0)
    if args == ["show", "-p", "ActiveState", "-p", "MainPID", "dofus-pts.service"]:
        if os.environ.get("SHOW_FAIL"):
            raise SystemExit(1)
        print("ActiveState=" + ("active" if running else "inactive"))
        print("MainPID=" + ("1234" if running else "0"))
        raise SystemExit(0)
    raise SystemExit("Unexpected systemctl arguments: " + repr(args))
if name == "mv":
    record()
    target = pathlib.Path(args[-1])
    if target.name == os.environ.get("FAIL_MV"):
        raise SystemExit(1)
    os.replace(args[-2], args[-1])
    raise SystemExit(0)
raise SystemExit("Unexpected mock command")
"""


class AccessTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.host = Path(self.temp.name)
        self.root = self.host / "root"
        self.runtime = self.host / "run"
        self.bin = self.host / "bin"
        for directory in (self.root, self.runtime / "lock", self.bin):
            directory.mkdir(parents=True)
        original = SCRIPT.read_text()
        replacements = {
            "root=/opt/dofus-pts": "root=" + shlex.quote(str(self.root)),
            "runtime=/run": "runtime=" + shlex.quote(str(self.runtime)),
            "[[ $EUID -eq 0 ]] || { echo 'Use sudo'; exit 1; }":
                "# Root check omitted only in this isolated unprivileged test copy.",
        }
        for old, new in replacements.items():
            self.assertEqual(original.count(old), 1, "Unexpected production-script shape")
            original = original.replace(old, new)
        self.script = self.host / "pts-access-test.sh"
        self.script.write_text(original)
        for command in ("nft", "systemctl", "mv"):
            path = self.bin / command
            path.write_text(MOCK)
            path.chmod(0o755)
        self.env = dict(os.environ, PATH=str(self.bin) + os.pathsep + os.environ["PATH"],
                        PTS_FAKE_HOST=str(self.host))
        for key in ("FAIL_NFT", "FAIL_MV", "STOP_STAYS_ACTIVE", "KILL_STAYS_ACTIVE", "STOP_FAIL", "SHOW_FAIL"):
            self.env.pop(key, None)
        (self.host / "game-running").write_text("yes")
        (self.root / "access-mode").write_text("public-tls")
        (self.host / "nft.rules").write_text("previous closed rules\n")

    def run_access(self, action, **failures):
        result = subprocess.run(["bash", str(self.script), action],
                                env=dict(self.env, **failures), text=True,
                                capture_output=True, timeout=15)
        self.assertNotIn("Unexpected ", result.stderr)
        self.assertNotIn("Traceback", result.stderr)
        # nginx may be checked for activity, but it must never be stopped/killed.
        for call in self.calls():
            if call["command"] == "systemctl" and call["args"][0] in ("stop", "kill"):
                self.assertEqual(call["args"][-1], "dofus-pts.service")
        return result

    def calls(self):
        path = self.host / "calls.jsonl"
        return [json.loads(line) for line in path.read_text().splitlines()] if path.exists() else []

    def was_open(self):
        for marker in (".access-open", ".public-access-open"):
            (self.root / marker).write_text("previous open marker\n")
        (self.host / "nft.rules").write_text("previous OPEN rules\n")

    def assert_markers_removed(self):
        self.assertFalse((self.root / ".access-open").exists())
        self.assertFalse((self.root / ".public-access-open").exists())

    def assert_emergency_closed(self, result):
        self.assertNotEqual(result.returncode, 0)
        self.assert_markers_removed()
        self.assertEqual((self.host / "game-running").read_text(), "no")
        rules = (self.host / "nft.rules").read_text()
        self.assertIn('iifname "lo" accept', rules)
        self.assertIn("tcp dport { 15555, 15556, 16337, 15882 } drop", rules)
        self.assertNotIn("saddr", rules)
        self.assertNotIn("443", rules)
        self.assertNotIn("Game access:", result.stdout)
        self.assertIn("Emergency game shutdown verified", result.stderr)

    def test_invalid_mode_status_is_strictly_read_only(self):
        self.was_open()
        (self.root / "access-mode").write_text("invalid-mode")
        before = {p: p.read_bytes() for p in self.root.iterdir()}
        rules_before = (self.host / "nft.rules").read_bytes()
        result = self.run_access("status")
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("Desired state: OPEN", result.stdout)
        self.assertEqual({p: p.read_bytes() for p in self.root.iterdir()}, before)
        self.assertEqual((self.host / "nft.rules").read_bytes(), rules_before)
        self.assertEqual((self.host / "game-running").read_text(), "yes")
        self.assertFalse((self.runtime / "lock/dofus-pts-access.lock").exists())
        self.assertTrue(all(c["command"] == "nft" and c["args"][0] == "list" for c in self.calls()))

    def test_open_prepares_both_markers_before_network_change(self):
        result = self.run_access("open")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertTrue((self.root / ".access-open").is_file())
        self.assertTrue((self.root / ".public-access-open").is_file())
        changes = [c for c in self.calls() if c["command"] == "nft" and c["args"][0] == "-f"]
        self.assertEqual(len(changes), 1)
        self.assertTrue(changes[0]["opened"])
        self.assertTrue(changes[0]["markers_prepared"])
        self.assertEqual((self.host / "game-running").read_text(), "yes")
        self.assertNotIn("443", (self.host / "nft.rules").read_text())

    def test_apply_restores_open_state_after_reboot(self):
        (self.root / ".access-open").write_text("open")
        result = self.run_access("apply")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertTrue((self.root / ".public-access-open").is_file())
        self.assertIn("tcp dport { 15555, 15556, 16337, 15882 } accept",
                      (self.host / "nft.rules").read_text())

    def test_wireguard_default_remains_compatible(self):
        (self.root / "access-mode").unlink()
        (self.root / ".public-access-open").write_text("old public mode")
        result = self.run_access("open")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertTrue((self.root / ".access-open").is_file())
        self.assertFalse((self.root / ".public-access-open").exists())
        self.assertIn('iifname "wg0" ip saddr 10.77.42.0/24 ip daddr 10.77.42.1',
                      (self.host / "nft.rules").read_text())
        (self.root / "admin-ip").write_text("10.77.42.2")
        result = self.run_access("close")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assert_markers_removed()
        self.assertIn("ip saddr 10.77.42.2 ip daddr 10.77.42.1",
                      (self.host / "nft.rules").read_text())
        self.assertEqual((self.host / "game-running").read_text(), "yes")

    def test_nft_open_apply_failure_closes_network_and_stops_game(self):
        self.was_open()
        result = self.run_access("open", FAIL_NFT="open-apply")
        self.assert_emergency_closed(result)

    def test_nft_check_failure_stops_game_without_claiming_network_closed(self):
        self.was_open()
        result = self.run_access("close", FAIL_NFT="check")
        self.assertNotEqual(result.returncode, 0)
        self.assert_markers_removed()
        self.assertEqual((self.host / "game-running").read_text(), "no")
        self.assertEqual((self.host / "nft.rules").read_text(), "previous OPEN rules\n")
        self.assertIn("network closure is NOT confirmed", result.stderr)
        self.assertNotIn("Game access: closed", result.stdout)

    def test_marker_write_failure_happens_before_any_open_transaction(self):
        self.was_open()
        (self.root / ".public-access-open.tmp").mkdir()
        result = self.run_access("open")
        self.assert_emergency_closed(result)
        open_applies = [c for c in self.calls() if c["command"] == "nft"
                        and c["args"][0] == "-f" and c["opened"]]
        self.assertEqual(open_applies, [])

    def test_access_marker_move_failure_closes_network_and_stops_game(self):
        result = self.run_access("open", FAIL_MV=".access-open")
        self.assert_emergency_closed(result)

    def test_second_marker_move_failure_removes_first_committed_marker(self):
        result = self.run_access("open", FAIL_MV=".public-access-open")
        self.assert_emergency_closed(result)

    def test_failed_graceful_stop_is_followed_by_verified_forced_stop(self):
        result = self.run_access("open", FAIL_MV=".access-open", STOP_STAYS_ACTIVE="1", STOP_FAIL="1")
        self.assert_emergency_closed(result)
        self.assertTrue(any(c["command"] == "systemctl" and c["args"][0] == "kill"
                            for c in self.calls()))

    def test_double_failure_never_claims_access_is_closed(self):
        self.was_open()
        result = self.run_access("close", FAIL_NFT="all",
                                 STOP_STAYS_ACTIVE="1", KILL_STAYS_ACTIVE="1")
        self.assertNotEqual(result.returncode, 0)
        self.assert_markers_removed()
        self.assertEqual((self.host / "nft.rules").read_text(), "previous OPEN rules\n")
        self.assertEqual((self.host / "game-running").read_text(), "yes")
        self.assertIn("game access may still be open", result.stderr)
        self.assertNotIn("Game access: closed", result.stdout)
        self.assertNotIn("Emergency game shutdown verified", result.stderr)

    def test_invalid_mode_mutation_fails_closed(self):
        self.was_open()
        (self.root / "access-mode").write_text("invalid-mode")
        result = self.run_access("apply")
        self.assert_emergency_closed(result)

    def test_invalid_admin_addresses_are_not_allowed(self):
        for address in ("224.0.0.1", "239.255.255.250", "ff02::1",
                        "::ffff:224.0.0.1", "::ffff:8.8.8.8",
                        "2001:4860:4860::8888%eth0", "8.8.8.8%eth0", "10.1.2.3"):
            with self.subTest(address=address):
                self.was_open()
                (self.root / "admin-public-ip").write_text(address)
                result = self.run_access("close")
                self.assertEqual(result.returncode, 0, result.stderr)
                self.assert_markers_removed()
                self.assertIn("Invalid admin-public-ip ignored", result.stderr)
                self.assertNotIn("saddr", (self.host / "nft.rules").read_text())
                self.assertEqual((self.host / "game-running").read_text(), "yes")

    def test_valid_global_ipv4_and_ipv6_admins_remain_allowed(self):
        for address, family in (("8.8.8.8", "ip"), ("2001:4860:4860::8888", "ip6")):
            with self.subTest(address=address):
                self.was_open()
                (self.root / "admin-public-ip").write_text(address)
                result = self.run_access("close")
                self.assertEqual(result.returncode, 0, result.stderr)
                self.assert_markers_removed()
                self.assertIn(f"{family} saddr {address} tcp dport",
                              (self.host / "nft.rules").read_text())
                self.assertEqual((self.host / "game-running").read_text(), "yes")


if __name__ == "__main__":
    unittest.main()
