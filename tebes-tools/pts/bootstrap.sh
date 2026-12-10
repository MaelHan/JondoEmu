#!/usr/bin/env bash
# Dedicated fresh Ubuntu 24.04 x86_64 VPS. Does not install a game release.
set -euo pipefail
[[ $EUID -eq 0 ]] || { echo 'Run with sudo'; exit 1; }
. /etc/os-release
[[ "$ID" == ubuntu && "$VERSION_ID" == 24.04 && "$(uname -m)" == x86_64 ]] || {
  echo 'Expected Ubuntu 24.04 x86_64'; exit 1;
}
[[ "${1:-}" == --fresh-vps ]] || {
  echo 'Usage: sudo bash bootstrap.sh --fresh-vps [actual-ssh-port]'; exit 1;
}
ssh_port=${2:-22}
[[ $ssh_port =~ ^[0-9]+$ ]] && (( ssh_port >= 1 && ssh_port <= 65535 )) || exit 1
if [[ -n "${SSH_CONNECTION:-}" && "${SSH_CONNECTION##* }" != "$ssh_port" ]]; then
  echo 'The selected SSH port differs from this connection; aborting to avoid lockout'; exit 1
fi
[[ ! -e /opt/dofus-pts/current ]] || {
  echo 'PTS already installed. Update the tools explicitly; do not bootstrap over a running instance.'; exit 1;
}
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
for file in pts-deploy.py pts-access.sh pts-peer.sh dofus-pts.service dofus-pts-access.service \
            dofus-pts-backup.service dofus-pts-backup.timer dofus-pts.logrotate; do
  [[ -f "$here/$file" ]] || { echo "Missing kit file: $file"; exit 1; }
done
apt-get update
apt-get install -y aspnetcore-runtime-10.0 python3 sqlite3 wireguard ufw nftables logrotate \
  ca-certificates libfontconfig1 fonts-dejavu-core
dotnet --list-runtimes
id dofuspts >/dev/null 2>&1 || useradd --system --user-group --home-dir /opt/dofus-pts --shell /usr/sbin/nologin dofuspts
install -d -m 755 /opt/dofus-pts /opt/dofus-pts/releases
install -d -m 700 /opt/dofus-pts/backups /opt/dofus-pts/failed-releases
install -d -m 750 -o dofuspts -g dofuspts /opt/dofus-pts/shared
for directory in bases config logs bundle; do
  install -d -m 750 -o dofuspts -g dofuspts "/opt/dofus-pts/shared/$directory"
done
install -m 755 "$here/pts-deploy.py" /usr/local/sbin/pts-deploy
install -m 755 "$here/pts-access.sh" /usr/local/sbin/pts-access
install -m 755 "$here/pts-peer.sh" /usr/local/sbin/pts-peer
for unit in dofus-pts.service dofus-pts-access.service dofus-pts-backup.service dofus-pts-backup.timer; do
  install -m 644 "$here/$unit" "/etc/systemd/system/$unit"
done
install -m 644 "$here/dofus-pts.logrotate" /etc/logrotate.d/dofus-pts
systemctl daemon-reload
# This independent gate also blocks earlier, overly broad UFW allow rules on game ports.
# It must be installed before the game service can ever start.
pts-access close
systemctl enable --now dofus-pts-access.service
ufw default deny incoming
ufw default allow outgoing
ufw default deny routed
ufw allow "$ssh_port/tcp"
ufw allow 51820/udp
# The nftables gate above still blocks these until pts-access open is explicitly called.
ufw allow in on wg0 from 10.77.42.0/24 to 10.77.42.1 port 5555,6337,8888,15881 proto tcp
ufw --force enable
install -d -m 700 /etc/wireguard
if [[ ! -e /etc/wireguard/wg0.conf ]]; then
  umask 077
  key="$(wg genkey)"
  printf '[Interface]\nAddress = 10.77.42.1/24\nListenPort = 51820\nPrivateKey = %s\n' "$key" > /etc/wireguard/wg0.conf
  unset key
fi
chmod 600 /etc/wireguard/wg0.conf
systemctl enable --now wg-quick@wg0
systemctl enable --now dofus-pts-backup.timer
echo 'Tools installed. Game access remains in maintenance; no release has been installed.'
echo 'Read README.md for a published release or a verified local package deployment.'
ufw status verbose
pts-access status
