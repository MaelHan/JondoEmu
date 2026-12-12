"""Create the public Windows PTS launcher kit from an already tested build.

Only an explicit list of distributable files is archived. Runtime profiles, accounts,
logs and caches can therefore never be pulled from a kit used for a native test.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import stat
from urllib.parse import urlsplit
import zipfile


def digest(path):
    value = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            value.update(block)
    return value.hexdigest()


def write_if_new(path, contents):
    if path.exists():
        if path.read_bytes() != contents:
            raise ValueError("Existing kit file differs; use a fresh kit directory: " + str(path))
        return
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(contents)


def copy_if_new(source, target, expected_hash=None):
    wanted = digest(source)
    if expected_hash is not None and wanted != expected_hash:
        raise ValueError("Build artifact does not match its manifest: " + str(source))
    if target.exists():
        if digest(target) != wanted:
            raise ValueError("Existing kit binary differs; use a fresh kit directory: " + str(target))
        return
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, target)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--build-root", type=Path, required=True)
    parser.add_argument("--release-directory", type=Path, required=True)
    parser.add_argument("--kit-directory", type=Path, required=True)
    parser.add_argument("--version", required=True)
    parser.add_argument("--source-sha", required=True)
    parser.add_argument("--endpoint", required=True)
    parser.add_argument("--archive-name", required=True)
    parser.add_argument("--packaging-revision", type=int, default=1)
    args = parser.parse_args()
    if not 1 <= args.packaging_revision <= 9999:
        raise ValueError("Packaging revision must be an integer between 1 and 9999")
    if not re.fullmatch(r"[a-zA-Z0-9][a-zA-Z0-9._-]{0,79}", args.version):
        raise ValueError("Invalid release version")
    if not re.fullmatch(r"[a-f0-9]{40}", args.source_sha):
        raise ValueError("Expected full lowercase source commit SHA")
    if not re.fullmatch(r"[a-zA-Z0-9][a-zA-Z0-9._-]+\.zip", args.archive_name):
        raise ValueError("Archive name must be one safe ZIP filename")
    endpoint = urlsplit(args.endpoint)
    if (endpoint.scheme != "https" or not endpoint.hostname or endpoint.port not in (None, 443)
            or endpoint.username is not None or endpoint.password is not None
            or endpoint.path not in ("", "/") or endpoint.query or endpoint.fragment
            or not re.fullmatch(r"[A-Za-z0-9.-]+", endpoint.hostname)):
        raise ValueError("Expected the public HTTPS PTS hostname without a path")
    authority = "https://" + endpoint.hostname.lower()
    templates = Path(__file__).with_name("portable-templates")
    release = args.release_directory.resolve()
    kit = args.kit_directory.resolve()
    build = args.build_root.resolve()
    launcher_manifest = json.loads((release / "manifest-launcher-win-x64.json").read_text(encoding="utf-8"))
    linux_manifest = json.loads((release / "manifest-linux-x64.json").read_text(encoding="utf-8"))
    for manifest in (launcher_manifest, linux_manifest):
        if manifest["version"] != args.version or manifest["source_commit"] != args.source_sha:
            raise ValueError("Build version/source mismatch")
    linux_files = {row["path"]: row for row in linux_manifest["files"]}
    kit.mkdir(parents=True, exist_ok=True)
    copy_if_new(release / launcher_manifest["full"], kit / "Jondo Emulator Launcher.exe", launcher_manifest["sha256"])
    for relative in (".jondo-root", "JondoFix/JondoFix.dll", "JondoModLoader/JondoModLoader.dll"):
        copy_if_new(build / "source" / relative, kit / relative, linux_files[relative]["sha256"])
    bundled_mods = (
        "mods/heroes/manifest.json", "mods/heroes/Heroes.dll",
        "mods/headhunters/manifest.json", "mods/headhunters/Headhunters.dll",
    )
    server_archive = release / f"JondoEmu-{args.version}-linux-x64.zip"
    with zipfile.ZipFile(server_archive) as server_zip:
        for relative in bundled_mods:
            member, = [name for name in server_zip.namelist()
                       if name == relative or name.endswith("/" + relative)]
            contents = server_zip.read(member)
            checked = linux_files[relative]
            if len(contents) != checked["size"] or hashlib.sha256(contents).hexdigest() != checked["sha256"]:
                raise ValueError(f"Bundled client mod differs from the server manifest: {relative}")
            write_if_new(kit / relative, contents)
    for filename in ("Lancer-PTS.ps1", "Lancer-PTS.cmd", "LIRE-MOI.txt"):
        content = (templates / (filename + ".in")).read_bytes()
        content = content.replace(b"__PTS_ENDPOINT__", authority.encode("ascii"))
        content = content.replace(b"__PTS_VERSION__", args.version.encode("ascii"))
        content = content.replace(b"__PTS_PACKAGING_REVISION__", str(args.packaging_revision).encode("ascii"))
        write_if_new(kit / filename, content)
    metadata = {"version": args.version, "source_commit": args.source_sha, "endpoint": authority,
                "packaging_revision": args.packaging_revision,
                "kind": "portable-windows-launcher", "game_client_included": False,
                "profile": "%LOCALAPPDATA%/DofusInfinite/PTS"}
    write_if_new(kit / "release.json", (json.dumps(metadata, indent=2) + "\n").encode("utf-8"))

    # This allowlist is deliberate: the test launcher may already have generated logs.
    names = [".jondo-root", "Jondo Emulator Launcher.exe", "JondoFix/JondoFix.dll",
             "JondoModLoader/JondoModLoader.dll", "Lancer-PTS.ps1", "Lancer-PTS.cmd", "LIRE-MOI.txt", "release.json"]
    names.extend(bundled_mods)
    files = []
    for name in names:
        path = kit / name
        attributes = getattr(path.lstat(), "st_file_attributes", 0)
        if path.is_symlink() or attributes & getattr(stat, "FILE_ATTRIBUTE_REPARSE_POINT", 0):
            raise ValueError("Links are not allowed in the portable kit")
        files.append({"path": name, "size": path.stat().st_size, "sha256": digest(path)})
    archive = release / args.archive_name
    if archive.exists():
        raise FileExistsError("A versioned archive already exists: " + str(archive))
    with zipfile.ZipFile(archive, "x", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as target:
        for item in files:
            info = zipfile.ZipInfo("DofusInfinite-PTS/" + item["path"], (2000, 1, 1, 0, 0, 0))
            info.create_system = 3
            info.external_attr = (stat.S_IFREG | 0o644) << 16
            info.compress_type = zipfile.ZIP_DEFLATED
            with (kit / item["path"]).open("rb") as source, target.open(info, "w") as output:
                shutil.copyfileobj(source, output, 1024 * 1024)
    with zipfile.ZipFile(archive) as check:
        if check.testzip() or len(check.infolist()) != len(files):
            raise ValueError("Portable ZIP failed integrity check")
        for item in files:
            data = check.read("DofusInfinite-PTS/" + item["path"])
            if len(data) != item["size"] or hashlib.sha256(data).hexdigest() != item["sha256"]:
                raise ValueError("Portable ZIP differs from checked source files")
    manifest = {**metadata, "platform": "win-x64", "full": archive.name,
                "archive_sha256": digest(archive), "archive_bytes": archive.stat().st_size,
                "entry_point": "DofusInfinite-PTS/Lancer-PTS.cmd", "files": files}
    manifest_name = ("manifest-pts-windows.json" if args.packaging_revision == 1
                     else f"manifest-pts-windows-r{args.packaging_revision}.json")
    manifest_path = release / manifest_name
    if manifest_path.exists():
        raise FileExistsError("A versioned manifest already exists: " + str(manifest_path))
    manifest_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"archive": str(archive), "manifest": str(manifest_path),
                      "sha256": manifest["archive_sha256"], "bytes": manifest["archive_bytes"],
                      "files": len(files), "kit_directory": str(kit)}, indent=2))


if __name__ == "__main__":
    main()