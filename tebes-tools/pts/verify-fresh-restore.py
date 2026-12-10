#!/usr/bin/env python3
"""Exercise the installed backup/restore on a private PTS with zero accounts."""
import fcntl
import json
import os
from pathlib import Path
import runpy
import sqlite3
import sys
import uuid

if os.geteuid() != 0 or sys.argv[1:] != ['--fresh-empty-pts']:
    raise SystemExit('Usage: sudo python3 verify-fresh-restore.py --fresh-empty-pts')
os.umask(0o077)
d = runpy.run_path('/usr/local/sbin/pts-deploy', run_name='pts_restore_verification')
root = d['ROOT']
if (root / '.access-open').exists():
    raise SystemExit('Refusing to run while tester access is open')
auth = root / 'shared/bases/auth.db'
with sqlite3.connect(auth.as_uri() + '?mode=ro', uri=True) as db:
    if db.execute('SELECT COUNT(*) FROM Accounts').fetchone()[0] != 0:
        raise SystemExit('Refusing: this verification is only for a fresh PTS without accounts')
with (root / '.deploy.lock').open('a') as lock:
    fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
    d['maintenance']()
    d['stop_cleanly']()
    fixture = root / 'shared/bases/pts_restore_verification.db'
    marker = root / 'shared/config/.pts-restore-verification'
    if fixture.exists() or marker.exists():
        raise SystemExit('Previous verification evidence exists; inspect before retrying')
    value = uuid.uuid4().hex
    with sqlite3.connect(fixture) as db:
        db.execute('CREATE TABLE Proof(Value TEXT NOT NULL)')
        db.execute('INSERT INTO Proof VALUES (?)', (value,))
    marker.write_text(value, encoding='ascii')
    backup = d['create_backup']('before-restore-verification', (root/'current').resolve())
    with sqlite3.connect(fixture) as db:
        db.execute("UPDATE Proof SET Value='changed-after-backup'")
    marker.write_text('changed-after-backup', encoding='ascii')
    quarantined = d['restore_backup'](backup)
    with sqlite3.connect(fixture) as db:
        assert db.execute('SELECT Value FROM Proof').fetchone()[0] == value
    assert marker.read_text(encoding='ascii') == value
    d['validate_databases'](root / 'shared/bases')
    fixture.unlink()
    marker.unlink()
    d['run']('systemctl', 'start', d['UNIT'])
    if not d['healthy']():
        raise SystemExit('Restored data passed integrity checks but server startup failed; keep maintenance closed')
    record = {
        'result':'passed', 'verified_at':d['stamp'](),
        'backup':str(backup), 'quarantined_test_state':str(quarantined),
        'sqlite_value_restored':True, 'config_value_restored':True,
        'all_databases_quick_check':'ok', 'service_restarted':True,
        'access':'maintenance',
    }
    d['atomic_json'](root/'restore-verification.json', record)
    print(json.dumps(record))
