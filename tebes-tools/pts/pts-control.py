#!/usr/bin/env python3
"""Commandes du menu Windows du PTS ; mises à jour et sauvegardes restent prioritaires."""
import argparse
import fcntl
import importlib.machinery
import importlib.util
import json
import os
from pathlib import Path
import signal
import subprocess
import sys

ROOT = Path('/opt/dofus-pts')
GAME = 'dofus-pts.service'
GATEWAY = 'nginx.service'
ACCESS = '/usr/local/sbin/pts-access'
DEPLOY = '/usr/local/sbin/pts-deploy'


def run(*command, check=True, timeout=120):
    # Keep firewall diagnostics and any administrative addresses out of menu output.
    result = subprocess.run(command, capture_output=True, text=True, timeout=timeout)
    if check:
        result.check_returncode()
    return result


def load_deploy():
    sys.dont_write_bytecode = True
    loader = importlib.machinery.SourceFileLoader('pts_deploy_control', DEPLOY)
    spec = importlib.util.spec_from_loader(loader.name, loader)
    module = importlib.util.module_from_spec(spec)
    loader.exec_module(module)
    if tuple(getattr(module, 'STATUS_FLAGS', ())) != ('publicGateway', 'enLinea', 'base_', 'servicios'):
        raise RuntimeError('deployment_helper_needs_update')
    return module


def unit_state(unit):
    value = run('systemctl', 'is-active', unit, check=False, timeout=10).stdout.strip()
    return value if value in ('active', 'inactive', 'failed', 'activating', 'deactivating') else 'unknown'


def lock_busy():
    try:
        with (ROOT / '.deploy.lock').open('rb') as lock:
            try:
                fcntl.flock(lock, fcntl.LOCK_SH | fcntl.LOCK_NB)
                return False
            except BlockingIOError:
                return True
    except FileNotFoundError:
        return False


def snapshot(module):
    try:
        mode = (ROOT / 'access-mode').read_text(encoding='ascii').strip()
    except FileNotFoundError:
        mode = 'wireguard'
    game, gateway = unit_state(GAME), unit_state(GATEWAY)
    opened = (ROOT / '.access-open').is_file()
    if mode == 'public-tls':
        opened = opened and (ROOT / '.public-access-open').is_file()
    ready = False
    if game == 'active':
        try:
            ready = module.gateway_ready(timeout=2) if mode == 'public-tls' else True
        except Exception:
            pass
    release = (ROOT / 'current').resolve().name if (ROOT / 'current').is_symlink() else None
    return {'game': game, 'gateway': gateway, 'access_open': opened,
            'ready': ready, 'mode': mode, 'version': release, 'busy': lock_busy()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=('start', 'stop', 'restart', 'status'))
    args = parser.parse_args()
    if os.geteuid() != 0:
        parser.error('Commande réservée à root sur le VPS')
    module = load_deploy()
    if args.action == 'status':
        print(json.dumps({'ok': True, 'action': args.action, **snapshot(module)}, ensure_ascii=True))
        return 0
    os.umask(0o077)
    with (ROOT / '.deploy.lock').open('a') as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            print(json.dumps({'ok': False, 'message':
                'Une mise à jour, une sauvegarde ou une commande est déjà en cours. Réessayez après sa fin.'}))
            return 3
        def interrupted(signum, frame):
            raise InterruptedError('interrupted')
        for sig in (signal.SIGTERM, signal.SIGINT, signal.SIGHUP):
            signal.signal(sig, interrupted)
        try:
            if args.action == 'start':
                current = snapshot(module)
                if (current['game'] == 'active' and current['gateway'] == 'active'
                        and current['access_open'] and module.healthy()):
                    current['ready'], current['busy'] = True, False
                    print(json.dumps({'ok': True, 'action': args.action,
                        'message': 'Déjà en marche. Accès des joueurs ouvert.', **current}))
                    return 0
            # Persist maintenance before any restart; an interruption cannot reopen access.
            run(ACCESS, 'close')
            if args.action == 'stop':
                run('systemctl', 'stop', GAME)
                details = run('systemctl', 'show', '-p', 'ActiveState', '-p', 'MainPID', GAME).stdout
                state = dict(line.split('=', 1) for line in details.splitlines() if '=' in line)
                if state.get('ActiveState') not in ('inactive', 'failed') or state.get('MainPID') != '0':
                    raise RuntimeError('game_stop_not_confirmed')
                message = 'Serveur de jeu arrêté. Accès des joueurs fermé.'
            else:
                run('systemctl', 'start', GATEWAY)
                run('systemctl', 'restart' if args.action == 'restart' else 'start', GAME)
                if not module.healthy():
                    raise RuntimeError('readiness_failed')
                run(ACCESS, 'open')
                message = 'Serveur de jeu prêt. Accès des joueurs ouvert.'
            # The completed command still owns the lock while constructing its response.
            state = snapshot(module)
            state['busy'] = False
            print(json.dumps({'ok': True, 'action': args.action, 'message': message, **state}))
            return 0
        except BaseException:
            try:
                run(ACCESS, 'close')
                message = 'Action non terminée. Accès des joueurs maintenu fermé ; consultez État.'
            except BaseException:
                message = 'Action non terminée et fermeture non confirmée. Vérification du VPS nécessaire.'
            print(json.dumps({'ok': False, 'action': args.action, 'message': message}))
            return 1


if __name__ == '__main__':
    try:
        raise SystemExit(main())
    except Exception:
        print(json.dumps({'ok': False, 'message':
            'Commande indisponible. Vérifiez l’installation des outils PTS sur le VPS.'}))
        raise SystemExit(1)
