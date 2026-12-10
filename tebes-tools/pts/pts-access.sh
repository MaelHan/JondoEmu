#!/usr/bin/env bash
# A dedicated nftables input guard. Never modifies the host's other nftables tables.
# Default is closed; opening permits game traffic on WireGuard only.
set -euo pipefail
[[ $EUID -eq 0 ]] || { echo 'Use sudo'; exit 1; }
[[ $# == 1 && "$1" =~ ^(open|close|apply|status)$ ]] || {
  echo 'Usage: pts-access open|close|apply|status'; exit 1;
}
root=/opt/dofus-pts
exec 9>/run/lock/dofus-pts-access.lock
flock -x 9
action=$1
if [[ "$action" == status ]]; then
  if [[ -f "$root/.access-open" ]]; then echo 'Desired state: OPEN (WireGuard only)';
  else echo 'Desired state: MAINTENANCE (loopback / configured admin only)'; fi
  nft list table inet dofus_pts
  exit
fi
mode=closed
if [[ "$action" == open ]]; then
  systemctl is-active --quiet dofus-pts.service || { echo 'Game service is not active'; exit 1; }
  mode=open
elif [[ "$action" == close ]]; then
  rm -f "$root/.access-open"
elif [[ -f "$root/.access-open" ]]; then
  mode=open
fi
admin_ip=''
if [[ "$mode" == closed && -f "$root/admin-ip" ]]; then
  if ! admin_ip=$(python3 - "$root/admin-ip" <<'PY'
import ipaddress, pathlib, sys
raw=pathlib.Path(sys.argv[1]).read_text().strip()
if raw:
    addr=ipaddress.ip_address(raw)
    net=ipaddress.ip_network('10.77.42.0/24')
    if addr not in net or addr in (net.network_address,net.broadcast_address,ipaddress.ip_address('10.77.42.1')):
        raise SystemExit('admin-ip must be one enrolled WireGuard client address')
    print(addr)
PY
  ); then
    admin_ip=''
    echo 'Invalid admin-ip ignored; maintenance permits loopback only' >&2
  fi
fi
umask 077
rules=$(mktemp /run/dofus-pts-access.XXXXXX)
trap 'rm -f "$rules"' EXIT
if nft list table inet dofus_pts >/dev/null 2>&1; then
  printf 'delete table inet dofus_pts\n' >> "$rules"
fi
cat >> "$rules" <<'NFT'
table inet dofus_pts {
  chain input {
    type filter hook input priority -10; policy accept;
    iifname "lo" accept
NFT
if [[ "$mode" == open ]]; then
  printf '    iifname "wg0" ip saddr 10.77.42.0/24 ip daddr 10.77.42.1 tcp dport { 5555, 6337, 8888, 15881 } accept\n' >> "$rules"
elif [[ -n "$admin_ip" ]]; then
  printf '    iifname "wg0" ip saddr %s ip daddr 10.77.42.1 tcp dport { 5555, 6337, 8888, 15881 } accept\n' "$admin_ip" >> "$rules"
fi
cat >> "$rules" <<'NFT'
    tcp dport { 5555, 5556, 6337, 8888, 15881 } drop
  }
}
NFT
# A failed transaction leaves the previous complete rule set in place.
nft -c -f "$rules"
nft -f "$rules"
if [[ "$action" == open ]]; then
  printf 'WireGuard access explicitly opened after validation\n' > "$root/.access-open.tmp"
  mv -f "$root/.access-open.tmp" "$root/.access-open"
fi
printf 'Game access: %s\n' "$mode"
