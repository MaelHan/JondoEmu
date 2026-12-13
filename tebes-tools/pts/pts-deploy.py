#!/usr/bin/env python3
"""Install a verified Linux package or published fork release; persistent data stays separate."""
import argparse
import datetime
try:
    import fcntl
except ImportError:  # Package checks/tests also run on the Windows build machine.
    fcntl = None
import hashlib
import http.client
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import signal
import socket
import sqlite3
import stat
import subprocess
import tarfile
import tempfile
import time
import urllib.request
import zipfile

ROOT = Path('/opt/dofus-pts')
REPO = 'MaelHan/JondoEmu'
UNIT = 'dofus-pts.service'
PORTS = (5555, 6337, 8888, 15881)
WRITABLE = ('bases', 'config', 'logs')
VERSION = re.compile(r'[A-Za-z0-9][A-Za-z0-9._-]{0,79}\Z')
SHA = re.compile(r'[0-9a-f]{40}\Z')
HEX256 = re.compile(r'[0-9a-f]{64}\Z')
RELEASE_RECORD = '.pts-release.json'
MAX_ARCHIVE = 4 * 1024**3
MAX_UNPACKED = 12 * 1024**3
SPACE_MARGIN = 512 * 1024**2
STATUS_LIMIT = 64 * 1024
STATUS_FLAGS = ('publicGateway', 'enLinea', 'base_', 'servicios')


def run(*args, check=True, capture=False):
    return subprocess.run(args, check=check, text=True,
                          stdout=subprocess.PIPE if capture else None,
                          stderr=subprocess.PIPE if capture else None)


def stamp():
    return datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S.%fZ')


def sha(path):
    with Path(path).open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def atomic_json(path, data):
    path = Path(path)
    temp = path.with_name(path.name + '.tmp')
    with temp.open('w', encoding='utf-8') as stream:
        json.dump(data, stream, indent=2)
        stream.write('\n')
        stream.flush()
        os.fsync(stream.fileno())
    temp.chmod(0o600)
    os.replace(temp, path)


def require_space(where, needed):
    if shutil.disk_usage(where).free < needed + SPACE_MARGIN:
        raise RuntimeError('Insufficient free space; keep at least 512 MiB after this operation')


def request(url):
    return urllib.request.urlopen(urllib.request.Request(
        url, headers={'User-Agent': 'DofusInfinite-PTS'}), timeout=90)


def download(asset, dest):
    url, size = asset['browser_download_url'], asset['size']
    if not url.startswith('https://github.com/' + REPO + '/releases/download/'):
        raise ValueError('Unexpected release URL')
    if not isinstance(size, int) or not 0 <= size <= MAX_ARCHIVE:
        raise ValueError('Unexpected asset size')
    require_space(dest.parent, size)
    received = 0
    with request(url) as src, dest.open('wb') as out:
        while chunk := src.read(1024 * 1024):
            received += len(chunk)
            if received > size:
                raise ValueError('Download exceeds declared asset size')
            out.write(chunk)
    if received != size:
        raise ValueError('Download size mismatch')
    digest = asset.get('digest')
    if digest and digest != 'sha256:' + sha(dest):
        raise ValueError('GitHub asset digest mismatch')


def safe_path(name):
    p = PurePosixPath(name)
    if (not name or '\\' in name or p.is_absolute() or '..' in p.parts
            or ':' in name or not p.parts or '\x00' in name):
        raise ValueError('Unsafe archive/manifest path')
    return p


def verify_extract(archive, manifest, dest, version, source_sha=None):
    archive, dest = Path(archive), Path(dest)
    if (manifest.get('version') != version or manifest.get('platform') != 'linux-x64'
            or manifest.get('full') != archive.name):
        raise ValueError('Unexpected manifest version/platform/archive name')
    if source_sha and manifest.get('source_commit') != source_sha:
        raise ValueError('Manifest source_commit differs from the expected full commit SHA')
    if manifest.get('archive_sha256') and sha(archive) != manifest['archive_sha256']:
        raise ValueError('Archive SHA-256 mismatch')
    entries = manifest.get('files')
    if not isinstance(entries, list) or not 0 < len(entries) <= 100000:
        raise ValueError('Invalid manifest file list')
    expected, total = {}, 0
    for entry in entries:
        p = safe_path(entry['path'])
        name, size, digest = str(p), entry['size'], entry['sha256']
        if (name in expected or p.parts[0] in WRITABLE or p.parts[:2] == ('mods', 'data')
                or name == RELEASE_RECORD
                or not isinstance(size, int) or size < 0 or not HEX256.fullmatch(digest)):
            raise ValueError('Duplicate, mutable, reserved or invalid manifest entry')
        total += size
        expected[name] = (size, digest)
    if total > MAX_UNPACKED:
        raise ValueError('Archive too large')
    require_space(dest.parent, total)
    with zipfile.ZipFile(archive) as z:
        actual = set()
        for info in z.infolist():
            p = safe_path(info.filename)
            mode = info.external_attr >> 16
            if (p.parts[0] != 'JondoEmu' or stat.S_ISLNK(mode)
                    or (len(p.parts) > 1 and p.parts[1] in WRITABLE)
                    or p.parts[1:3] == ('mods', 'data')):
                raise ValueError('Unexpected archive root, mutable directory or link')
            if info.is_dir():
                continue
            name = str(PurePosixPath(*p.parts[1:]))
            if name in actual or name not in expected or expected[name][0] != info.file_size:
                raise ValueError('Unexpected archive file: ' + name)
            actual.add(name)
        if actual != set(expected):
            raise ValueError('Archive/manifest file lists differ')
        z.extractall(dest)
    package = dest / 'JondoEmu'
    for name, (_, digest) in expected.items():
        if sha(package / name) != digest:
            raise ValueError('File digest mismatch: ' + name)
    for name in ('.jondo-root', 'Jondo Server', 'datos/world.zip'):
        if not (package / name).is_file():
            raise ValueError('Required server file missing: ' + name)
    return package


def obtain_package(version, tmp, package_file=None, manifest_file=None, source_sha=None):
    if package_file:
        archive = Path(package_file).resolve(strict=True)
        manifest_path = Path(manifest_file).resolve(strict=True)
        manifest = json.loads(manifest_path.read_text(encoding='utf-8-sig'))
        source = 'local-package'
    else:
        with request(f'https://api.github.com/repos/{REPO}/releases/tags/{version}') as response:
            release = json.load(response)
        if release['tag_name'] != version or release['draft']:
            raise ValueError('Release is not published')
        assets = {asset['name']: asset for asset in release['assets']}
        names = (f'JondoEmu-{version}-linux-x64.zip', 'manifest-linux-x64.json')
        for name in names:
            if name not in assets:
                raise ValueError('Missing published Linux asset: ' + name)
            download(assets[name], tmp / name)
        archive, manifest_path = tmp / names[0], tmp / names[1]
        manifest = json.loads(manifest_path.read_text(encoding='utf-8-sig'))
        with request(f'https://api.github.com/repos/{REPO}/commits/{version}') as response:
            release_sha = json.load(response)['sha']
        if source_sha and source_sha != release_sha:
            raise ValueError('Published tag differs from the expected commit SHA')
        if manifest.get('source_commit') and manifest['source_commit'] != release_sha:
            raise ValueError('Published manifest and tag identify different commits')
        source_sha, source = release_sha, 'github-release'
        # Older fork manifests omit this field; the public tag supplies its provenance.
        manifest['source_commit'] = source_sha
    if not source_sha or not SHA.fullmatch(source_sha):
        raise ValueError('A full, lowercase 40-character source commit SHA is required')
    package = verify_extract(archive, manifest, tmp / 'unpacked', version, source_sha)
    record = {'version': version, 'source_commit': source_sha, 'repository': REPO,
              'source': source, 'archive_sha256': sha(archive),
              'manifest_sha256': sha(manifest_path), 'prepared_at': stamp()}
    return package, record


def activate(target):
    link = ROOT / '.next'
    link.unlink(missing_ok=True)
    link.symlink_to(target)
    os.replace(link, ROOT / 'current')


def active():
    return run('systemctl', 'is-active', '--quiet', UNIT, check=False, capture=True).returncode == 0


def stop_cleanly():
    run('systemctl', 'stop', UNIT)
    if active():
        raise RuntimeError('Server still active after stop')
    result = run('systemctl', 'show', '-p', 'Result', '--value', UNIT, capture=True).stdout.strip()
    if result in ('timeout', 'watchdog', 'oom-kill'):
        raise RuntimeError('Server did not stop cleanly (' + result + '); inspect it before backup')


def gateway_ready(timeout):
    # A direct connection neither follows redirects nor uses HTTP proxy settings.
    connection = http.client.HTTPConnection('127.0.0.1', 8888, timeout=timeout)
    try:
        connection.request('GET', '/api/estado', headers={
            'X-Real-IP': '127.0.0.1', 'Accept': 'application/json', 'Connection': 'close'})
        response = connection.getresponse()
        if response.status != 200:
            return False
        body = response.read(STATUS_LIMIT + 1)
        if len(body) > STATUS_LIMIT:
            return False
        status = json.loads(body)
        return isinstance(status, dict) and all(status.get(flag) is True for flag in STATUS_FLAGS)
    finally:
        connection.close()


def healthy(seconds=240):
    try:
        access_mode = (ROOT / 'access-mode').read_text(encoding='ascii').strip()
    except FileNotFoundError:
        access_mode = 'wireguard'
    except (OSError, UnicodeError):
        return False
    if access_mode not in ('wireguard', 'public-tls'):
        return False
    deadline, stable = time.monotonic() + seconds, 0
    while time.monotonic() < deadline:
        if active():
            try:
                for port in PORTS:
                    remaining = deadline - time.monotonic()
                    if remaining <= 0:
                        return False
                    with socket.create_connection(('127.0.0.1', port), timeout=min(1, remaining)):
                        pass
                if access_mode == 'public-tls':
                    remaining = deadline - time.monotonic()
                    if remaining <= 0:
                        return False
                    if not gateway_ready(timeout=min(2, remaining)):
                        raise ValueError('Public TLS status is not ready')
                if time.monotonic() >= deadline:
                    return False
                stable += 1
                if stable >= 3:
                    return True
            except (OSError, ValueError, http.client.HTTPException):
                stable = 0
        else:
            stable = 0
        time.sleep(min(3, max(0, deadline - time.monotonic())))
    return False


def maintenance(close=True):
    run('/usr/local/sbin/pts-access', 'close' if close else 'open')


def validate_databases(bases):
    for path in Path(bases).glob('*.db'):
        with sqlite3.connect(path.resolve().as_uri() + '?mode=ro', uri=True) as db:
            if db.execute('PRAGMA quick_check').fetchall() != [('ok',)]:
                raise RuntimeError('SQLite integrity check failed: ' + path.name)


def state_size(shared):
    total = 0
    for name in ('bases', 'config'):
        folder = shared / name
        if folder.is_symlink() or not folder.is_dir():
            raise ValueError('Expected a real persistent directory: ' + name)
        for path in folder.rglob('*'):
            if path.is_symlink():
                raise ValueError('Refusing to back up a symlink in persistent data')
            if path.is_file():
                total += path.stat().st_size
    return total


def create_backup(prefix, previous=None):
    if active():
        raise RuntimeError('Backup requires the server to be stopped')
    shared = ROOT / 'shared'
    require_space(ROOT / 'backups', state_size(shared))
    validate_databases(shared / 'bases')
    path = ROOT / 'backups' / f'{prefix}-{stamp()}.tar.gz'
    temp = path.with_name(path.name + '.partial')
    try:
        run('tar', '-C', str(shared), '-czf', str(temp), '--', 'bases', 'config')
        temp.chmod(0o600)
        # Read the complete compressed stream before making this backup visible.
        run('tar', '-tzf', str(temp), capture=True)
        os.replace(temp, path)
        atomic_json(str(path) + '.json', {'sha256': sha(path), 'created_at': stamp(),
                    'previous_release': str(previous) if previous else None})
    finally:
        temp.unlink(missing_ok=True)
    return path


def restore_backup(path):
    path = Path(path)
    if active():
        raise RuntimeError('Restore requires the server to be stopped')
    record = json.loads(Path(str(path) + '.json').read_text(encoding='utf-8'))
    if sha(path) != record['sha256']:
        raise RuntimeError('Backup digest mismatch; restore aborted')
    with tarfile.open(path, 'r:gz') as archive:
        total = 0
        for member in archive.getmembers():
            p = safe_path(member.name)
            if p.parts[0] not in ('bases', 'config') or not (member.isdir() or member.isfile()):
                raise ValueError('Unexpected backup archive entry')
            total += member.size
    require_space(ROOT, total)
    with tempfile.TemporaryDirectory(prefix='.restore-', dir=ROOT) as temp:
        restored = Path(temp)
        run('tar', '-C', str(restored), '-xzf', str(path))
        if not all((restored / name).is_dir() for name in ('bases', 'config')):
            raise ValueError('Backup lacks bases/config')
        validate_databases(restored / 'bases')
        failed = ROOT / 'backups' / ('failed-state-' + stamp())
        failed.mkdir(mode=0o700)
        for name in ('bases', 'config'):
            (ROOT / 'shared' / name).rename(failed / name)
            (restored / name).rename(ROOT / 'shared' / name)
    return failed


def prune_backups():
    # Never prune a snapshot referenced by the latest transaction or preserve a partial file.
    protected = set()
    transaction = ROOT / 'last-deployment.json'
    if transaction.exists():
        protected.add(json.loads(transaction.read_text(encoding='utf-8')).get('backup'))
    for pattern, keep in (('daily-*.tar.gz', 7), ('before-*.tar.gz', 5)):
        archives = sorted((ROOT / 'backups').glob(pattern), key=lambda p: p.stat().st_mtime, reverse=True)
        for path in archives[keep:]:
            if str(path) not in protected:
                path.unlink()
                Path(str(path) + '.json').unlink(missing_ok=True)


def daily_backup():
    current = ROOT / 'current'
    if not current.is_symlink():
        print('No installed server; daily backup skipped')
        return
    previous, running = current.resolve(strict=True), active()
    was_open = (ROOT / '.access-open').exists()
    maintenance()
    completed = False
    try:
        stop_cleanly()
        backup = create_backup('daily', previous)
        if running:
            run('systemctl', 'start', UNIT)
            if not healthy():
                raise RuntimeError('Server did not recover after backup; access remains closed')
        completed = True
        if running and was_open:
            maintenance(False)
        prune_backups()
        print('Daily backup:', backup)
    finally:
        # A failed archive must not leave the service stopped; keep access closed until review.
        if running and not completed and not active():
            run('systemctl', 'start', UNIT, check=False)



def link_persistent_mod_data(package):
    # The native mod host writes to mods/data/<id>. Releases are read-only to the
    # service; keep this state in config so existing backup/restore covers it too.
    config = ROOT / 'shared' / 'config'
    if config.is_symlink() or not config.is_dir():
        raise ValueError('Expected a real persistent config directory')
    persistent = config / 'mod-data'
    if persistent.is_symlink() or (persistent.exists() and not persistent.is_dir()):
        raise ValueError('Expected a real persistent mod-data directory')
    if not persistent.exists():
        persistent.mkdir(mode=0o750)
        owner = config.stat()
        os.chown(persistent, owner.st_uid, owner.st_gid)
        persistent.chmod(0o750)
    mods = package / 'mods'
    if mods.is_symlink() or (mods.exists() and not mods.is_dir()):
        raise ValueError('Expected a real packaged mods directory')
    mods.mkdir(mode=0o755, exist_ok=True)
    mods.chmod(0o755)
    data = mods / 'data'
    if data.exists() or data.is_symlink():
        raise ValueError('Mutable mod data must not be included in a release')
    data.symlink_to(persistent, target_is_directory=True)


def stage(version, package_file, manifest_file, source_sha):
    target = ROOT / 'releases' / version
    with tempfile.TemporaryDirectory(prefix='.staging-', dir=ROOT / 'releases') as temp:
        package, record = obtain_package(version, Path(temp), package_file, manifest_file, source_sha)
        if target.exists():
            existing = json.loads((target / RELEASE_RECORD).read_text(encoding='utf-8'))
            if any(existing.get(k) != record[k] for k in ('source_commit', 'archive_sha256')):
                raise ValueError('Version already staged with different content; use a new version')
            # A previous interrupted attempt may have staged this exact package before stopping.
            target.rename(ROOT / 'failed-releases' / f'stale-{version}-{stamp()}')
        # Root uses umask 077 for private snapshots; published data must still be readable
        # by the unprivileged game service after it leaves the temporary directory.
        package.chmod(0o755)
        for path in package.rglob('*'):
            path.chmod(0o755 if path.is_dir() else 0o644)
        for name in WRITABLE:
            (package / name).symlink_to(ROOT / 'shared' / name, target_is_directory=True)
        link_persistent_mod_data(package)
        (package / 'Jondo Server').chmod(0o755)
        atomic_json(package / RELEASE_RECORD, record)
        package.rename(target)
    return target, record


def deploy(version, package_file=None, manifest_file=None, source_sha=None):
    current = ROOT / 'current'
    previous = current.resolve(strict=True) if current.is_symlink() else None
    if previous == ROOT / 'releases' / version:
        journal = ROOT / 'last-deployment.json'
        if journal.exists():
            last = json.loads(journal.read_text(encoding='utf-8'))
            if (last.get('target_release') == str(previous)
                    and last.get('phase') != 'ready-maintenance'):
                raise RuntimeError('Previous deployment was interrupted; keep maintenance closed '
                                   'and recover from last-deployment.json before retrying')
        record = json.loads((previous / RELEASE_RECORD).read_text(encoding='utf-8'))
        if source_sha and source_sha != record['source_commit']:
            raise ValueError('Installed version has a different source commit')
        if package_file and sha(Path(package_file)) != record['archive_sha256']:
            raise ValueError('Installed version has a different package digest')
        print('Already installed:', version, '(access state unchanged)')
        return
    target, record = stage(version, package_file, manifest_file, source_sha)
    transaction = {'version': version, 'source_commit': record['source_commit'],
                   'previous_release': str(previous) if previous else None,
                   'target_release': str(target), 'started_at': stamp(), 'phase': 'staged'}
    atomic_json(ROOT / 'last-deployment.json', transaction)
    maintenance()  # Deliberately remains closed on success AND on failure.
    backup = None
    try:
        stop_cleanly()
        backup = create_backup('before-' + version, previous)
        transaction.update(backup=str(backup), phase='backed-up')
        atomic_json(ROOT / 'last-deployment.json', transaction)
        activate(target)
        transaction['phase'] = 'starting'
        atomic_json(ROOT / 'last-deployment.json', transaction)
        run('systemctl', 'start', UNIT)
        if not healthy():
            raise RuntimeError('New release failed readiness checks (TCP and public TLS status when enabled)')
        run('systemctl', 'enable', UNIT)
        transaction.update(phase='ready-maintenance', completed_at=stamp())
        atomic_json(ROOT / 'last-deployment.json', transaction)
        print(f'Installed {version}, commit {record["source_commit"]}; snapshot: {backup}')
        print('Access remains CLOSED. Validate the real client before: sudo pts-access open')
    except BaseException:
        transaction['phase'] = 'rollback-starting'
        atomic_json(ROOT / 'last-deployment.json', transaction)
        run('systemctl', 'stop', UNIT)
        if active():
            raise RuntimeError('Cannot restore while the failed server is active; access remains closed')
        if backup:
            restore_backup(backup)
        if previous:
            activate(previous)
            run('systemctl', 'start', UNIT)
            if not healthy():
                transaction['phase'] = 'rollback-failed'
                atomic_json(ROOT / 'last-deployment.json', transaction)
                raise RuntimeError('Rollback failed; inspect journal and snapshot; access remains closed')
        else:
            current.unlink(missing_ok=True)
        # Preserve evidence without blocking a fresh verified attempt using the same version.
        if target.exists():
            target.rename(ROOT / 'failed-releases' / f'{version}-{stamp()}')
        transaction.update(phase='rolled-back-maintenance', completed_at=stamp())
        atomic_json(ROOT / 'last-deployment.json', transaction)
        raise
    # A retention failure must never roll back an otherwise successful deployment.
    try:
        prune_backups()
    except OSError as exc:
        print('Deployment succeeded; backup retention needs attention:', type(exc).__name__)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('tag', nargs='?', help='Exact published fork release tag')
    parser.add_argument('--version', help='Version identifier for a local package')
    parser.add_argument('--source-sha', help='Expected full 40-character lowercase commit SHA')
    parser.add_argument('--package', type=Path, help='Local verified Linux ZIP')
    parser.add_argument('--manifest', type=Path, help='Local Linux JSON manifest')
    parser.add_argument('--check-package', action='store_true', help='Verify/extract locally; do not install')
    parser.add_argument('--backup', action='store_true', help='Consistent scheduled backup, with short downtime')
    args = parser.parse_args()
    version = args.version or args.tag
    if args.tag and args.version:
        parser.error('Use a positional release tag OR --version')
    if bool(args.package) != bool(args.manifest):
        parser.error('--package and --manifest are required together')
    if args.package and not args.source_sha:
        parser.error('Local packages require --source-sha')
    if args.source_sha and not SHA.fullmatch(args.source_sha):
        parser.error('--source-sha must be 40 lowercase hexadecimal characters')
    if args.backup:
        if version or args.package or args.check_package or args.source_sha:
            parser.error('--backup cannot be combined with a deployment')
    elif not version or not VERSION.fullmatch(version):
        parser.error('Supply a safe version identifier or published tag')
    if args.check_package:
        if not args.package:
            parser.error('--check-package requires a local package and manifest')
        with tempfile.TemporaryDirectory(prefix='pts-check-') as temp:
            _, record = obtain_package(version, Path(temp), args.package, args.manifest, args.source_sha)
        print('Package verified:', record['version'], record['source_commit'], record['archive_sha256'])
        return
    if getattr(os, 'geteuid', lambda: -1)() != 0 or fcntl is None:
        parser.error('Installation/backup must run as root on Linux')
    os.umask(0o077)
    # Give a normal service stop a chance to restart/roll back safely. A power loss
    # or SIGKILL still requires inspection of the persistent transaction journal.
    def interrupted(signum, frame):
        raise InterruptedError('Operation interrupted by signal ' + str(signum))
    signal.signal(signal.SIGTERM, interrupted)
    with (ROOT / '.deploy.lock').open('a') as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            if args.backup:
                print('Deployment/backup already active; scheduled backup skipped')
                return
            raise RuntimeError('Another deployment or backup is running')
        if args.backup:
            daily_backup()
        else:
            deploy(version, args.package, args.manifest, args.source_sha)


if __name__ == '__main__':
    main()
