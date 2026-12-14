#!/usr/bin/env python3
"""Export committed sources and package an isolated, tested Linux PTS build.

This program never starts the game, publishes a release, reads the live databases,
or modifies the source repository. Used by build-pts-release.ps1.
"""
from __future__ import annotations

import argparse
from contextlib import closing
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import shutil
import sqlite3
import stat
import struct
import subprocess
import tarfile
import zipfile

STEPS = [
    "client-JondoFix", "client-JondoModLoader", "client-JondoOpenWorld",
    "client-Heroes", "client-Headhunters", "server-linux-publish",
    "server-mod-heroes", "test-mod-heroes",
    "server-mod-headhunters", "test-mod-headhunters",
    "server-mod-playerbots", "test-mod-playerbots",
]


def git(repo: Path, *arguments: str) -> bytes:
    return subprocess.check_output([
        "git", "--no-optional-locks", "-c", "core.autocrlf=false", "-c", "core.eol=lf",
        "-C", str(repo), *arguments,
    ])


def validate_commit(repo: Path, sha: str) -> str:
    if not re.fullmatch(r"[0-9a-fA-F]{40}", sha):
        raise ValueError("SourceCommit must be a full 40-character commit SHA")
    resolved = git(repo, "rev-parse", "--verify", sha + "^{commit}").decode().strip()
    if resolved != sha.lower():
        raise ValueError("SourceCommit must name the commit itself")
    return resolved


def validate_version(version: str) -> str:
    if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]{0,79}", version) or version.endswith("."):
        raise ValueError("Version must be one safe release identifier, at most 80 characters")
    return version


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def write_json(path: Path, value: object) -> None:
    path.write_text(json.dumps(value, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def export_git(repo: Path, sha: str, destination: Path, archive: Path,
               paths: list[str] | None = None) -> dict:
    validate_commit(repo, sha)
    destination.mkdir(parents=True, exist_ok=True)
    git(repo, "archive", "--format=tar", "--output=" + str(archive), sha,
        *( ["--", *paths] if paths else [] ))
    with tarfile.open(archive, "r:") as source:
        members = source.getmembers()
        # Check the complete archive before writing any member. A link must never
        # let an export or a later build refer back to the developer's installation.
        for member in members:
            name = PurePosixPath(member.name)
            if (name.is_absolute() or ".." in name.parts or "\\" in member.name
                    or ":" in member.name or not (member.isfile() or member.isdir())):
                raise ValueError("Unsupported or unsafe Git archive member: " + member.name)
        for member in members:
            target = destination.joinpath(*PurePosixPath(member.name).parts)
            if member.isdir():
                target.mkdir(parents=True, exist_ok=True)
            else:
                target.parent.mkdir(parents=True, exist_ok=True)
                with source.extractfile(member) as src, target.open("wb") as dst:
                    shutil.copyfileobj(src, dst, 1024 * 1024)
    return {"source_commit": sha, "archive_sha256": sha256(archive),
            "archive_bytes": archive.stat().st_size, "destination": str(destination)}


def verify_source(repo: Path, sha: str, source: Path) -> dict:
    checked = 0
    changed = []
    for record in git(repo, "ls-tree", "-r", "-z", sha).split(b"\0"):
        if not record:
            continue
        metadata, raw_name = record.split(b"\t", 1)
        mode, kind, expected = metadata.split()
        name = raw_name.decode("utf-8")
        path = source / name
        if kind != b"blob" or mode == b"120000" or path.is_symlink() or not path.is_file():
            changed.append(name)
            continue
        data = path.read_bytes()
        actual = hashlib.sha1(f"blob {len(data)}\0".encode("ascii") + data).hexdigest()
        checked += 1
        if actual != expected.decode("ascii"):
            changed.append(name)
    result = {"source_commit": sha, "checked_files": checked,
              "changed_tracked_files": changed, "passed": not changed}
    if changed:
        raise ValueError("Snapshot differs from committed Git bytes: " + ", ".join(changed[:20]))
    return result


def package(repo: Path, sha: str, version: str, root: Path) -> dict:
    sha = validate_commit(repo, sha)
    version = validate_version(version)
    results = json.loads((root / "build-results.json").read_text(encoding="utf-8-sig"))
    step_names = [row.get("step") for row in results] if isinstance(results, list) else []
    if (not isinstance(results, list) or step_names not in (STEPS, STEPS + ["launcher-win-publish"])
            or any(row.get("exit_code") != 0 for row in results)):
        raise ValueError("All isolated build and test gates must have completed successfully")
    source = root / "source"
    verification = verify_source(repo, sha, source)
    write_json(root / "source-verification.json", verification)
    stage = root / "package" / "JondoEmu"
    stage.mkdir(parents=True, exist_ok=True)
    export_git(repo, sha, stage, root / "package-data.tar", [".jondo-root", "datos", "content"])
    server = source / "host-artifacts/server/publish/Jondo.Unity.Server/release_linux-x64/Jondo Server"
    with server.open("rb") as stream:
        header = stream.read(20)
    if (len(header) != 20 or header[:4] != b"\x7fELF" or header[4:6] != b"\x02\x01"
            or struct.unpack("<H", header[18:20])[0] != 62):
        raise ValueError("Published server must be a Linux ELF64 x86-64 executable")
    shutil.copy2(server, stage / "Jondo Server")
    for name in ("JondoFix", "JondoModLoader"):
        (stage / name).mkdir(exist_ok=True)
        shutil.copy2(source / name / (name + ".dll"), stage / name / (name + ".dll"))
    shutil.copy2(source / "JondoOpenWorld/JondoOpenWorld.dll", stage / "mods/JondoOpenWorld.dll")
    required = [".jondo-root", "Jondo Server", "datos/world.zip"]
    for name in ("Heroes", "Headhunters"):
        required += [f"mods/{name.lower()}/{leaf}" for leaf in
                     (name + ".Server.dll", name + ".dll", "manifest.json")]
    # Playerbots is server-only, but mandatory when the PTS config enables it.
    required += ["mods/playerbots/Playerbots.Server.dll", "mods/playerbots/manifest.json"]
    for name in required:
        if not (stage / name).is_file():
            raise ValueError("Missing required package file: " + name)
    files = []
    for path in sorted(stage.rglob("*")):
        relative = path.relative_to(stage).as_posix()
        attributes = getattr(path.lstat(), "st_file_attributes", 0)
        if path.is_symlink() or attributes & getattr(stat, "FILE_ATTRIBUTE_REPARSE_POINT", 0):
            raise ValueError("Link in package: " + relative)
        if relative.split("/")[0] in {"bases", "config", "logs"} or relative == ".pts-release.json":
            raise ValueError("Mutable or reserved path in package: " + relative)
        if path.is_file():
            files.append({"path": relative, "size": path.stat().st_size, "sha256": sha256(path)})
    dist = root / "dist"
    dist.mkdir(exist_ok=True)
    name = f"JondoEmu-{version}-linux-x64.zip"
    archive = dist / name
    if archive.exists():
        raise FileExistsError("Refusing to overwrite a release archive: " + str(archive))
    # Stable ZIP entry timestamps and explicit Unix modes, even when building on Windows.
    with zipfile.ZipFile(archive, "x", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as target:
        for entry in files:
            info = zipfile.ZipInfo("JondoEmu/" + entry["path"], date_time=(2000, 1, 1, 0, 0, 0))
            info.create_system = 3
            info.external_attr = (stat.S_IFREG | (0o755 if entry["path"] == "Jondo Server" else 0o644)) << 16
            info.compress_type = zipfile.ZIP_DEFLATED
            with (stage / entry["path"]).open("rb") as src, target.open(info, "w", force_zip64=True) as dst:
                shutil.copyfileobj(src, dst, 1024 * 1024)
    manifest = {"version": version, "platform": "linux-x64", "full": name,
                "source_commit": sha, "archive_sha256": sha256(archive), "files": files}
    manifest_path = dist / "manifest-linux-x64.json"
    write_json(manifest_path, manifest)
    with zipfile.ZipFile(archive) as check:
        if check.testzip() is not None or len(check.infolist()) != len(files):
            raise ValueError("ZIP integrity check failed")
        for entry in files:
            info = check.getinfo("JondoEmu/" + entry["path"])
            if info.file_size != entry["size"] or hashlib.sha256(check.read(info)).hexdigest() != entry["sha256"]:
                raise ValueError("ZIP contents do not match manifest: " + entry["path"])
    result = {"version": version, "source_commit": sha, "archive": str(archive),
              "manifest": str(manifest_path), "archive_sha256": manifest["archive_sha256"],
              "archive_bytes": archive.stat().st_size, "files": len(files),
              "uncompressed_bytes": sum(row["size"] for row in files),
              "server_sha256": sha256(server), "server_format": "ELF64 x86-64",
              "native_linux_started": False, "actual_game_client_tested": False}
    if "launcher-win-publish" in step_names:
        launcher = source / "host-artifacts/launcher/publish/Jondo.Unity.Launcher/release_win-x64/Jondo Emulator Launcher.exe"
        with launcher.open("rb") as stream:
            launcher_magic = stream.read(2)
        if launcher_magic != b"MZ":
            raise ValueError("Published Windows launcher is not a PE executable")
        launcher_name = f"Jondo-Launcher-{version}-win-x64.exe"
        shutil.copy2(launcher, dist / launcher_name)
        launcher_manifest = {"version": version, "platform": "win-x64", "source_commit": sha,
                             "full": launcher_name, "size": launcher.stat().st_size,
                             "sha256": sha256(launcher), "native_client_tested": False}
        write_json(dist / "manifest-launcher-win-x64.json", launcher_manifest)
        result["launcher"] = launcher_manifest
    write_json(root / "package-result.json", result)
    return result


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("operation", choices=["export", "package"])
    parser.add_argument("--repository", type=Path, required=True)
    parser.add_argument("--source-sha", required=True)
    parser.add_argument("--build-root", type=Path, required=True)
    parser.add_argument("--version")
    args = parser.parse_args()
    args.repository = args.repository.resolve()
    args.build_root = args.build_root.resolve()
    if args.build_root == args.repository or args.repository in args.build_root.parents:
        raise ValueError("Build root must be outside the source repository")
    sha = validate_commit(args.repository, args.source_sha)
    if args.operation == "export":
        if (args.build_root / "source").exists():
            raise FileExistsError("Refusing to reuse a source snapshot; choose a fresh build root")
        result = export_git(args.repository, sha, args.build_root / "source", args.build_root / "source.tar")
        result["source_tree"] = git(args.repository, "rev-parse", sha + "^{tree}").decode().strip()
        result["excludes_dirty_worktree"] = True
        result["line_endings"] = "canonical Git bytes (core.autocrlf=false, core.eol=lf)"
        # The publish gate needs a fresh writable world fixture. This is reconstructed
        # only from the committed ZIP, never copied from a running installation.
        bases = args.build_root / "source/bases"
        bases.mkdir(exist_ok=True)
        world = bases / "world.db"
        if world.exists():
            raise FileExistsError("Refusing to reuse a test database: " + str(world))
        with zipfile.ZipFile(args.build_root / "source/datos/world.zip") as fixture:
            entries = [item for item in fixture.infolist() if item.filename == "world.db"]
            if len(entries) != 1:
                raise ValueError("Committed world.zip must contain exactly one world.db entry")
            with fixture.open(entries[0]) as src, world.open("xb") as dst:
                shutil.copyfileobj(src, dst, 1024 * 1024)
        with closing(sqlite3.connect(world.as_uri() + "?mode=ro", uri=True)) as database:
            if database.execute("PRAGMA quick_check").fetchall() != [("ok",)]:
                raise ValueError("The reconstructed test world failed SQLite quick_check")
        result["test_world_source"] = "committed datos/world.zip"
        write_json(args.build_root / "source-provenance.json", result)
    else:
        if not args.version:
            parser.error("--version is required for package")
        result = package(args.repository, sha, args.version, args.build_root)
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
