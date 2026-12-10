"""Real temporary SQLite/tar data with mocked systemd/network; never touches a real service."""
import importlib.util
import json
import os
from pathlib import Path
import sqlite3
import subprocess
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location('pts_operations', Path(__file__).with_name('pts-deploy.py'))
pts = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pts)


class OperationTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)
        for folder in ('releases', 'failed-releases', 'backups', 'shared/bases', 'shared/config', 'shared/logs'):
            (self.root / folder).mkdir(parents=True, exist_ok=True)
        self.db = self.root / 'shared/bases/world.db'
        with sqlite3.connect(self.db) as db:
            db.execute('create table state (value text)')
            db.execute('insert into state values (?)', ('before',))
        (self.root / 'shared/config/settings.json').write_text('{"setting":"before"}')
        self.old = self.root / 'releases/old'
        self.old.mkdir()
        (self.root / 'current').symlink_to(self.old)
        (self.root / '.access-open').write_text('open')
        self.running, self.calls = True, []
        self.root_patch = patch.object(pts, 'ROOT', self.root)
        self.run_patch = patch.object(pts, 'run', self.fake_run)
        self.root_patch.start()
        self.run_patch.start()

    def tearDown(self):
        self.run_patch.stop()
        self.root_patch.stop()
        self.temp.cleanup()

    def fake_run(self, *args, check=True, capture=False):
        self.calls.append(args)
        if args[0] == 'systemctl':
            if args[1] == 'stop':
                self.running = False
            if args[1] == 'start':
                self.running = True
            code = 0 if args[1] != 'is-active' or self.running else 3
            return subprocess.CompletedProcess(args, code, stdout='success\n', stderr='')
        if args[0] == '/usr/local/sbin/pts-access':
            flag = self.root / '.access-open'
            if args[1] == 'close':
                flag.unlink(missing_ok=True)
            else:
                flag.write_text('open')
            return subprocess.CompletedProcess(args, 0, stdout='', stderr='')
        if args[0] == 'tar':
            return subprocess.run(args, check=check, text=True, capture_output=capture)
        raise AssertionError('Unexpected external command: ' + repr(args))

    def fake_stage(self, version, *unused):
        target = self.root / 'releases' / version
        target.mkdir()
        return target, {'source_commit': '1' * 40}

    def value(self):
        with sqlite3.connect(self.db) as db:
            return db.execute('select value from state').fetchone()[0]

    def mutate(self):
        with sqlite3.connect(self.db) as db:
            db.execute('update state set value=?', ('changed-by-new-release',))

    def test_successful_deploy_keeps_maintenance(self):
        with patch.object(pts, 'stage', self.fake_stage), patch.object(pts, 'healthy', return_value=True):
            pts.deploy('new')
        self.assertEqual((self.root / 'current').resolve(), self.root / 'releases/new')
        self.assertFalse((self.root / '.access-open').exists())
        self.assertEqual(self.value(), 'before')
        self.assertEqual(json.loads((self.root / 'last-deployment.json').read_text())['phase'], 'ready-maintenance')

    def test_failed_release_rolls_back_sqlite_and_allows_retry(self):
        checks = iter((False, True))
        def healthy():
            result = next(checks)
            if not result:
                self.mutate()
            return result
        with patch.object(pts, 'stage', self.fake_stage), patch.object(pts, 'healthy', healthy):
            with self.assertRaises(RuntimeError):
                pts.deploy('new')
        self.assertEqual((self.root / 'current').resolve(), self.old)
        self.assertEqual(self.value(), 'before')
        self.assertFalse((self.root / 'releases/new').exists())
        self.assertFalse((self.root / '.access-open').exists())
        self.assertTrue(list((self.root / 'failed-releases').glob('new-*')))
        self.assertTrue(list((self.root / 'backups').glob('failed-state-*')))
        with patch.object(pts, 'stage', self.fake_stage), patch.object(pts, 'healthy', return_value=True):
            pts.deploy('new')
        self.assertEqual((self.root / 'current').resolve(), self.root / 'releases/new')

    def test_daily_backup_restores_previous_open_access_after_health(self):
        with patch.object(pts, 'healthy', return_value=True):
            pts.daily_backup()
        self.assertTrue(self.running)
        self.assertTrue((self.root / '.access-open').exists())
        self.assertEqual(len(list((self.root / 'backups').glob('daily-*.tar.gz'))), 1)
        self.assertEqual(self.value(), 'before')

    def test_daily_backup_failure_restarts_service_but_keeps_access_closed(self):
        with patch.object(pts, 'create_backup', side_effect=OSError('simulated disk failure')):
            with self.assertRaises(OSError):
                pts.daily_backup()
        self.assertTrue(self.running)
        self.assertFalse((self.root / '.access-open').exists())

    def test_daily_backup_keeps_existing_maintenance(self):
        (self.root / '.access-open').unlink()
        with patch.object(pts, 'healthy', return_value=True):
            pts.daily_backup()
        self.assertFalse((self.root / '.access-open').exists())

    def test_first_install_failure_restores_empty_state_and_allows_retry(self):
        (self.root / 'current').unlink()
        with patch.object(pts, 'stage', self.fake_stage), patch.object(pts, 'healthy', return_value=False):
            with self.assertRaises(RuntimeError):
                pts.deploy('first')
        self.assertFalse((self.root / 'current').exists())
        self.assertFalse((self.root / 'releases/first').exists())
        self.assertEqual(self.value(), 'before')
        with patch.object(pts, 'stage', self.fake_stage), patch.object(pts, 'healthy', return_value=True):
            pts.deploy('first')
        self.assertEqual((self.root / 'current').resolve(), self.root / 'releases/first')

    def test_interrupted_deployment_is_not_silently_reported_installed(self):
        (self.old / pts.RELEASE_RECORD).write_text(json.dumps({'source_commit': '1' * 40}))
        pts.atomic_json(self.root / 'last-deployment.json', {
            'target_release': str(self.old), 'phase': 'starting'})
        with self.assertRaisesRegex(RuntimeError, 'interrupted'):
            pts.deploy('old')
        self.assertEqual(self.calls, [])

    def test_staged_orphan_is_replaced_and_readable_under_private_umask(self):
        record = {'source_commit': '1' * 40, 'archive_sha256': '2' * 64}
        def fake_package(version, temp, *args):
            package = temp / 'unpacked/JondoEmu'
            (package / 'datos').mkdir(parents=True)
            (package / 'datos/world.zip').write_bytes(b'committed fixture')
            (package / 'Jondo Server').write_bytes(b'binary')
            return package, record
        target = self.root / 'releases/orphan'
        target.mkdir()
        (target / pts.RELEASE_RECORD).write_text(json.dumps(record))
        before = os.umask(0o077)
        try:
            with patch.object(pts, 'obtain_package', fake_package):
                staged, _ = pts.stage('orphan', None, None, '1' * 40)
        finally:
            os.umask(before)
        self.assertEqual(staged, target)
        self.assertEqual((staged / 'datos').stat().st_mode & 0o777, 0o755)
        self.assertEqual((staged / 'datos/world.zip').stat().st_mode & 0o777, 0o644)
        self.assertEqual((staged / 'Jondo Server').stat().st_mode & 0o777, 0o755)
        self.assertEqual((staged / 'bases').resolve(), self.root / 'shared/bases')
        self.assertTrue(list((self.root / 'failed-releases').glob('stale-orphan-*')))

    def test_wal_database_backup_and_restore_preserve_committed_value(self):
        self.running = False
        # A cold server may still have WAL sidecars after an earlier crash. Keep
        # this connection open to ensure tar really includes an uncheckpointed WAL.
        connection = sqlite3.connect(self.db)
        try:
            connection.execute('PRAGMA journal_mode=WAL')
            connection.execute('PRAGMA wal_autocheckpoint=0')
            connection.execute('update state set value=?', ('saved-in-wal',))
            connection.commit()
            self.assertTrue(Path(str(self.db) + '-wal').exists())
            backup = pts.create_backup('daily', self.old)
        finally:
            connection.close()
        self.mutate()
        pts.restore_backup(backup)
        self.assertEqual(self.value(), 'saved-in-wal')

    def test_corrupted_backup_rejected_before_touching_live_data(self):
        self.running = False
        backup = pts.create_backup('daily', self.old)
        with backup.open('ab') as stream:
            stream.write(b'corrupted')
        self.mutate()
        with self.assertRaises(RuntimeError):
            pts.restore_backup(backup)
        self.assertEqual(self.value(), 'changed-by-new-release')
        self.assertFalse(list((self.root / 'backups').glob('failed-state-*')))

    def test_live_backup_is_refused(self):
        with self.assertRaises(RuntimeError):
            pts.create_backup('daily', self.old)

    def test_bad_sqlite_database_blocks_backup(self):
        self.running = False
        self.db.write_bytes(b'not a SQLite database')
        with self.assertRaises(sqlite3.DatabaseError):
            pts.create_backup('daily', self.old)
        self.assertFalse(list((self.root / 'backups').glob('daily-*.tar.gz')))

    def test_retention_keeps_seven_daily_and_five_preupdate(self):
        for prefix, total in (('daily', 9), ('before-version', 7)):
            for index in range(total):
                path = self.root / 'backups' / f'{prefix}-{index}.tar.gz'
                path.write_bytes(b'archive')
                Path(str(path) + '.json').write_text('{}')
                os.utime(path, (index + 1, index + 1))
        pts.prune_backups()
        self.assertEqual(len(list((self.root / 'backups').glob('daily-*.tar.gz'))), 7)
        self.assertEqual(len(list((self.root / 'backups').glob('before-*.tar.gz'))), 5)


if __name__ == '__main__':
    unittest.main(verbosity=2)
