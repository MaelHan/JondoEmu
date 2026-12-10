"""Read a .NET single-file manifest without executing or extracting the application.

Format references (Microsoft.NET.HostModel):
https://github.com/dotnet/runtime/blob/main/src/installer/managed/Microsoft.NET.HostModel/Bundle/Manifest.cs
https://github.com/dotnet/runtime/blob/main/src/installer/managed/Microsoft.NET.HostModel/Bundle/FileEntry.cs
https://github.com/dotnet/runtime/blob/main/src/installer/managed/Microsoft.NET.HostModel/Bundle/Bundler.cs
"""
import argparse
import hashlib
import io
import json
from pathlib import Path
import struct
import zlib


def read_string(stream):
    length = 0
    for shift in range(0, 35, 7):
        byte = stream.read(1)
        if len(byte) != 1:
            raise ValueError("Truncated string length")
        length |= (byte[0] & 127) << shift
        if not byte[0] & 128:
            break
    else:
        raise ValueError("Invalid string length")
    if length > 1_000_000:
        raise ValueError("Unexpectedly long bundle path")
    value = stream.read(length)
    if len(value) != length:
        raise ValueError("Truncated string")
    return value.decode("utf-8")


def windows_exports(data, pe):
    sections = struct.unpack_from("<H", data, pe + 6)[0]
    optional_size = struct.unpack_from("<H", data, pe + 20)[0]
    optional = pe + 24
    if struct.unpack_from("<H", data, optional)[0] != 0x20b:
        return []
    export_rva = struct.unpack_from("<I", data, optional + 112)[0]
    table = optional + optional_size

    def offset(rva):
        for index in range(sections):
            virtual_size, virtual, raw_size, raw = struct.unpack_from("<IIII", data, table + index * 40 + 8)
            if virtual <= rva < virtual + max(virtual_size, raw_size):
                return raw + rva - virtual
        raise ValueError("Export RVA is outside the PE sections")

    if export_rva == 0:
        return []
    directory = offset(export_rva)
    count = struct.unpack_from("<I", data, directory + 24)[0]
    names = offset(struct.unpack_from("<I", data, directory + 32)[0])
    if count > 100000:
        raise ValueError("Invalid PE export count")
    result = []
    for index in range(count):
        location = offset(struct.unpack_from("<I", data, names + 4 * index)[0])
        end = data.index(b"\0", location, location + 4096)
        result.append(data[location:end].decode("ascii"))
    return result


def inspect(path, require_windows_launcher=False, repository=None):
    data = path.read_bytes()
    signature = bytes.fromhex("8b1202b96a612038727b930214d7a03213f5b9e6efae3318ee3b2dce24b36aae")
    marker = data.find(signature)
    if marker < 8:
        raise ValueError("No supported .NET bundle marker")
    offset = struct.unpack_from("<q", data, marker - 8)[0]
    if not 0 < offset < len(data) - 12:
        raise ValueError("Invalid bundle header offset")
    reader = io.BytesIO(data)
    reader.seek(offset)
    major, minor, count = struct.unpack("<IIi", reader.read(12))
    if major not in (2, 6) or minor != 0 or not 1 <= count <= 10000:
        raise ValueError("Unsupported bundle manifest version/count")
    bundle_id = read_string(reader)
    deps_offset, deps_size, config_offset, config_size, flags = struct.unpack("<qqqqQ", reader.read(40))
    entries = {}
    for _ in range(count):
        file_offset, size = struct.unpack("<qq", reader.read(16))
        compressed = struct.unpack("<q", reader.read(8))[0] if major >= 6 else 0
        file_type = reader.read(1)[0]
        name = read_string(reader)
        stored_size = compressed or size
        if (name in entries or min(file_offset, size, compressed) < 0
                or file_offset + stored_size > offset):
            raise ValueError("Invalid bundle entry: " + name)
        entries[name] = {"offset": file_offset, "size": size, "compressed": compressed, "type": file_type}

    def contents(name):
        entry = entries[name]
        blob = data[entry["offset"]:entry["offset"] + (entry["compressed"] or entry["size"])]
        if entry["compressed"]:
            blob = zlib.decompress(blob, -15)
        if len(blob) != entry["size"]:
            raise ValueError("Embedded file size mismatch: " + name)
        return blob

    config_names = [name for name in entries if name.endswith(".runtimeconfig.json")]
    if len(config_names) != 1:
        raise ValueError("Expected one runtime configuration")
    runtime = json.loads(contents(config_names[0]))["runtimeOptions"]
    included = runtime.get("includedFrameworks", [])
    self_contained = (bool(included) and not runtime.get("framework") and not runtime.get("frameworks"))
    is_windows_x64 = False
    static_runtime = False
    if data[:2] == b"MZ":
        pe = struct.unpack_from("<I", data, 0x3c)[0]
        is_windows_x64 = data[pe:pe+4] == b"PE\0\0" and struct.unpack_from("<H", data, pe+4)[0] == 0x8664
        static_runtime = "DotNetRuntimeInfo" in windows_exports(data, pe)
    runtime_files = [name for name in ("coreclr.dll", "clrjit.dll", "System.Private.CoreLib.dll") if name in entries]
    runtime_present = len(runtime_files) == 3 or (static_runtime and "System.Private.CoreLib.dll" in runtime_files)
    if require_windows_launcher and (not self_contained or not is_windows_x64 or not runtime_present):
        raise ValueError("Launcher does not include the required Windows x64 .NET runtime")
    if repository:
        dll = contents("Jondo Emulator Launcher.dll")
        if repository.encode("utf-8") not in dll:
            raise ValueError("The expected fork repository metadata is absent")
    return {"path": str(path), "sha256": hashlib.sha256(data).hexdigest(), "bytes": len(data),
            "bundle_version": f"{major}.{minor}", "bundle_id": bundle_id, "embedded_files": count,
            "self_contained": self_contained, "windows_x64": is_windows_x64,
            "static_runtime_host_export": static_runtime,
            "runtime_libraries": runtime_files, "runtime_configuration": runtime,
            "expected_repository_found": repository, "application_executed": False}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path", type=Path)
    parser.add_argument("--require-windows-launcher", action="store_true")
    parser.add_argument("--repository")
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    result = inspect(args.path, args.require_windows_launcher, args.repository)
    text = json.dumps(result, indent=2) + "\n"
    if args.report:
        args.report.write_text(text, encoding="utf-8")
    print(text)
