"""Packaging smoke tests with synthetic files; never builds or starts the game."""
import hashlib
from contextlib import closing
import importlib.util
import json
from pathlib import Path
import sqlite3
import subprocess
import sys
import tempfile
import unittest
import zipfile

spec = importlib.util.spec_from_file_location("package_pts_release", Path(__file__).with_name("package-pts-release.py"))
builder = importlib.util.module_from_spec(spec)
spec.loader.exec_module(builder)


class ReleaseBuilderTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="pts-builder-test-")
        self.root = Path(self.temporary.name)
        self.repo = self.root / "repository"
        self.repo.mkdir()
        self.run_git("init", "-q")
        self.run_git("config", "user.name", "PTS packaging test")
        self.run_git("config", "user.email", "packaging-test@example.invalid")
        self.run_git("config", "core.autocrlf", "false")
        (self.repo / "datos").mkdir()
        (self.repo / "content").mkdir()
        (self.repo / ".jondo-root").write_text("fixture\n", encoding="utf-8")
        (self.repo / "content/example.txt").write_bytes(b"committed\nsecond line\n")
        fixture = self.root / "fixture.db"
        with closing(sqlite3.connect(fixture)) as database:
            database.execute("CREATE TABLE fixture (value TEXT)")
            database.commit()
        with zipfile.ZipFile(self.repo / "datos/world.zip", "w") as archive:
            archive.write(fixture, "world.db")
        self.run_git("add", ".")
        self.run_git("commit", "-qm", "Synthetic test fixture")
        self.sha = self.run_git("rev-parse", "HEAD").strip()
        self.run_git("config", "core.autocrlf", "true")
        # Dirty content must never be included in a release export.
        (self.repo / "content/example.txt").write_bytes(b"uncommitted private change\r\n")
        self.build = self.root / "build"
        self.build.mkdir()
        subprocess.run([sys.executable, str(Path(builder.__file__)), "export", "--repository", str(self.repo),
                        "--source-sha", self.sha, "--build-root", str(self.build)], check=True, capture_output=True)

    def run_git(self, *args):
        return subprocess.check_output(["git", "-C", str(self.repo), *args], text=True).strip()

    def make_outputs(self):
        def write(relative, content):
            path = self.build / relative
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(content)
        # Only an ELF header is needed for packaging tests. This is deliberately not
        # a runnable binary, and these tests do not claim native application validation.
        header = bytearray(20)
        header[:6] = b"\x7fELF\x02\x01"
        header[18] = 62
        write("source/host-artifacts/server/publish/Jondo.Unity.Server/release_linux-x64/Jondo Server", header)
        for name in ("JondoFix", "JondoModLoader", "JondoOpenWorld"):
            write(f"source/{name}/{name}.dll", b"synthetic module")
        for name in ("Heroes", "Headhunters"):
            for leaf in (name + ".Server.dll", name + ".dll", "manifest.json"):
                write(f"package/JondoEmu/mods/{name.lower()}/{leaf}", b"synthetic module")
        for leaf in ("Playerbots.Server.dll", "manifest.json"):
            write(f"package/JondoEmu/mods/playerbots/{leaf}", b"synthetic playerbots package")
        builder.write_json(self.build / "build-results.json", [{"step": step, "exit_code": 0} for step in builder.STEPS])

    def test_export_uses_committed_lf_bytes_and_fresh_sqlite_fixture(self):
        self.assertEqual((self.build / "source/content/example.txt").read_bytes(), b"committed\nsecond line\n")
        self.assertEqual((self.repo / "content/example.txt").read_bytes(), b"uncommitted private change\r\n")
        report = builder.verify_source(self.repo, self.sha, self.build / "source")
        self.assertTrue(report["passed"])
        self.assertTrue((self.build / "source/bases/world.db").is_file())
        self.assertFalse((self.repo / "bases").exists())

    def test_zip_manifest_covers_every_file_and_preserves_executable_mode(self):
        self.make_outputs()
        result = builder.package(self.repo, self.sha, "pts-test", self.build)
        manifest = json.loads(Path(result["manifest"]).read_text(encoding="utf-8"))
        self.assertEqual(hashlib.sha256(Path(result["archive"]).read_bytes()).hexdigest(), manifest["archive_sha256"])
        with zipfile.ZipFile(result["archive"]) as archive:
            self.assertEqual({"JondoEmu/" + item["path"] for item in manifest["files"]}, set(archive.namelist()))
            self.assertEqual((archive.getinfo("JondoEmu/Jondo Server").external_attr >> 16) & 0o777, 0o755)
            self.assertFalse(any(name.startswith("JondoEmu/bases/") for name in archive.namelist()))
        self.assertFalse(result["native_linux_started"])

    def test_changed_snapshot_is_rejected(self):
        self.make_outputs()
        (self.build / "source/content/example.txt").write_text("changed", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "Snapshot differs"):
            builder.package(self.repo, self.sha, "pts-test", self.build)

    def test_mutable_package_paths_are_rejected(self):
        self.make_outputs()
        (self.build / "package/JondoEmu/config").mkdir()
        (self.build / "package/JondoEmu/config/private.json").write_text("{}", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "Mutable or reserved"):
            builder.package(self.repo, self.sha, "pts-test", self.build)

    def test_missing_playerbots_module_cannot_be_packaged(self):
        self.make_outputs()
        (self.build / "package/JondoEmu/mods/playerbots/Playerbots.Server.dll").unlink()
        with self.assertRaisesRegex(ValueError, "Missing required package file: mods/playerbots/Playerbots.Server.dll"):
            builder.package(self.repo, self.sha, "pts-test", self.build)

    def test_failed_test_gate_cannot_be_packaged(self):
        self.make_outputs()
        results = [{"step": step, "exit_code": 0} for step in builder.STEPS]
        results[-1]["exit_code"] = 1
        builder.write_json(self.build / "build-results.json", results)
        with self.assertRaisesRegex(ValueError, "gates"):
            builder.package(self.repo, self.sha, "pts-test", self.build)

    def tearDown(self):
        self.temporary.cleanup()


if __name__ == "__main__":
    unittest.main()
