#!/usr/bin/env bash
# A dedicated nftables input guard. Never modifies the host's other nftables tables.
# WireGuard is the initial mode; public-tls requires the TLS gateway.
set -euo pipefail
[[ $EUID -eq 0 ]] || { echo 'Use sudo'; exit 1; }
[[ $# == 1 && "$1" =~ ^(open|close|apply|status)$ ]] || {
  echo 'Usage: pts-access open|close|apply|status'; exit 1;
}
root=/opt/dofus-pts
runtime=/run
action=$1
access_mode=wireguard
mode=closed
admin_ip=''
admin_public_ip=''
rules=''

load_access_mode() {
  access_mode=wireguard
  if [[ -f "$root/access-mode" ]]; then
    access_mode="$(cat "$root/access-mode")"
  fi
  case "$access_mode" in
    wireguard|public-tls) ;;
    *) access_mode=invalid ;;
  esac
}

# Status does not create/truncate a lock, change markers, or apply any rule.
if [[ "$action" == status ]]; then
  if [[ -e "$runtime/lock/dofus-pts-access.lock" ]]; then
    exec 9<"$runtime/lock/dofus-pts-access.lock"
    flock -s 9
  fi
  load_access_mode
  if [[ "$access_mode" == invalid ]]; then
    echo 'Invalid access-mode; status leaves the stored state unchanged' >&2
  fi
  if [[ -f "$root/.access-open" ]]; then echo "Desired state: OPEN ($access_mode)";
  else echo "Desired state: MAINTENANCE ($access_mode; configured admin only)"; fi
  nft list table inet dofus_pts
  [[ "$access_mode" != invalid ]] || exit 2
  exit 0
fi

exec 9>"$runtime/lock/dofus-pts-access.lock"
flock -x 9
umask 077

write_rules() {
  local target=$1 desired=$2 allow_admin=$3 family
  : > "$target" || return 1
  if nft list table inet dofus_pts >/dev/null 2>&1; then
    printf 'delete table inet dofus_pts\n' >> "$target" || return 1
  fi
  cat >> "$target" <<'NFT' || return 1
table inet dofus_pts {
  chain input {
    type filter hook input priority -10; policy accept;
    iifname "lo" accept
NFT
  if [[ "$access_mode" == wireguard && "$desired" == open ]]; then
    printf '    iifname "wg0" ip saddr 10.77.42.0/24 ip daddr 10.77.42.1 tcp dport { 5555, 6337, 8888, 15881 } accept\n' >> "$target" || return 1
  elif [[ "$access_mode" == wireguard && "$allow_admin" == yes && -n "$admin_ip" ]]; then
    printf '    iifname "wg0" ip saddr %s ip daddr 10.77.42.1 tcp dport { 5555, 6337, 8888, 15881 } accept\n' "$admin_ip" >> "$target" || return 1
  fi
  if [[ "$access_mode" == public-tls && "$desired" == open ]]; then
    printf '    tcp dport { 15555, 15556, 16337, 15882 } accept\n' >> "$target" || return 1
  elif [[ "$access_mode" == public-tls && "$allow_admin" == yes && -n "$admin_public_ip" ]]; then
    family=ip
    [[ "$admin_public_ip" != *:* ]] || family=ip6
    printf '    %s saddr %s tcp dport { 15555, 15556, 16337, 15882 } accept\n' "$family" "$admin_public_ip" >> "$target" || return 1
  fi
  cat >> "$target" <<'NFT' || return 1
    tcp dport { 5555, 5556, 6337, 8888, 15881 } drop
    tcp dport { 15555, 15556, 16337, 15882 } drop
  }
}
NFT
}

game_is_stopped() {
  local details key value state='' main_pid=''
  details=$(systemctl show -p ActiveState -p MainPID dofus-pts.service) || return 1
  while IFS='=' read -r key value; do
    case "$key" in
      ActiveState) state=$value ;;
      MainPID) main_pid=$value ;;
    esac
  done <<< "$details"
  [[ "$state" == inactive || "$state" == failed ]] && [[ "$main_pid" == 0 ]]
}

stop_game_for_safety() {
  systemctl stop dofus-pts.service ||
    echo 'Graceful emergency stop failed; checking the game service' >&2
  if game_is_stopped; then return 0; fi
  echo 'Game shutdown is not confirmed; forcing the game service to stop' >&2
  systemctl kill --kill-who=all --signal=KILL dofus-pts.service ||
    echo 'Forced game stop failed' >&2
  # A manual stop also cancels Restart=always; never stop the HTTPS gateway.
  systemctl stop dofus-pts.service ||
    echo 'Final game stop request failed' >&2
  game_is_stopped
}

emergency_close() {
  local network_closed=no markers_removed=no game_stopped=no
  echo 'Access update failed; attempting emergency closure' >&2
  # HTTP requests are gated immediately; TCP closure is independently verified below.
  if rm -f -- "$root/.access-open" "$root/.public-access-open" &&
      [[ ! -e "$root/.access-open" && ! -L "$root/.access-open" &&
         ! -e "$root/.public-access-open" && ! -L "$root/.public-access-open" ]]; then
    markers_removed=yes
  fi
  if [[ -z "$rules" ]]; then
    rules=$(mktemp "$runtime/dofus-pts-access.XXXXXX") || rules=''
  fi
  # Rebuild against the current table, since the failed operation may already have
  # committed its nft transaction. Emergency closure permits loopback only.
  if [[ -n "$rules" ]] && write_rules "$rules" closed no &&
      nft -c -f "$rules" && nft -f "$rules"; then
    network_closed=yes
  fi
  if stop_game_for_safety; then game_stopped=yes; fi
  if [[ "$network_closed" == yes ]]; then
    echo 'Emergency network rules applied: loopback only' >&2
  else
    echo 'CRITICAL: network closure is NOT confirmed' >&2
  fi
  if [[ "$game_stopped" == yes ]]; then
    echo 'Emergency game shutdown verified: inactive/failed with MainPID=0' >&2
  else
    echo 'CRITICAL: game shutdown is NOT confirmed' >&2
  fi
  if [[ "$markers_removed" != yes ]]; then
    echo 'CRITICAL: persisted open markers could not be removed' >&2
  fi
  if [[ "$network_closed" != yes && "$game_stopped" != yes ]]; then
    echo 'CRITICAL: game access may still be open; manual intervention is required' >&2
  fi
}

finish() {
  local code=$1
  trap - EXIT HUP INT TERM
  set +e
  if [[ "$code" != 0 ]]; then emergency_close; fi
  if [[ -n "$rules" ]]; then rm -f -- "$rules"; fi
  rm -f -- "$root/.access-open.tmp" "$root/.public-access-open.tmp" ||
    echo 'Temporary marker cleanup failed' >&2
  exit "$code"
}
trap 'finish "$?"' EXIT
trap 'exit 129' HUP
trap 'exit 130' INT
trap 'exit 143' TERM

load_access_mode
[[ "$access_mode" != invalid ]] || { echo 'Correct access-mode before changing access' >&2; exit 2; }
if [[ "$action" == open ]]; then
  systemctl is-active --quiet dofus-pts.service || { echo 'Game service is not active' >&2; exit 1; }
  if [[ "$access_mode" == public-tls ]]; then
    systemctl is-active --quiet nginx.service || { echo 'TLS gateway is not active' >&2; exit 1; }
  fi
  mode=open
elif [[ "$action" == apply && -f "$root/.access-open" ]]; then
  mode=open
fi

if [[ "$access_mode" == wireguard && "$mode" == closed && -f "$root/admin-ip" ]]; then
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
if [[ "$access_mode" == public-tls && "$mode" == closed && -f "$root/admin-public-ip" ]]; then
  if ! admin_public_ip=$(python3 - "$root/admin-public-ip" <<'PY'
import ipaddress, pathlib, sys
raw=pathlib.Path(sys.argv[1]).read_text().strip()
if '%' in raw:
    raise SystemExit('admin-public-ip must not contain an IPv6 scope identifier')
addr=ipaddress.ip_address(raw)
if addr.version == 6 and addr.ipv4_mapped is not None:
    raise SystemExit('admin-public-ip must use a native IPv4 or IPv6 address')
if not addr.is_global or addr.is_multicast:
    raise SystemExit('admin-public-ip must be one global unicast address')
print(addr)
PY
  ); then
    admin_public_ip=''
    echo 'Invalid admin-public-ip ignored; no external stream access in maintenance' >&2
  fi
fi

rules=$(mktemp "$runtime/dofus-pts-access.XXXXXX")
write_rules "$rules" "$mode" yes
if [[ "$mode" == open ]]; then
  # Finish every potentially failing marker write before opening the network.
  printf 'Access explicitly opened after validation: %s\n' "$access_mode" > "$root/.access-open.tmp"
  if [[ "$access_mode" == public-tls ]]; then
    printf 'HTTPS game routes explicitly opened after validation\n' > "$root/.public-access-open.tmp"
  fi
else
  rm -f -- "$root/.access-open" "$root/.public-access-open"
fi
nft -c -f "$rules"
nft -f "$rules"
if [[ "$mode" == open ]]; then
  mv -fT -- "$root/.access-open.tmp" "$root/.access-open"
  if [[ "$access_mode" == public-tls ]]; then
    mv -fT -- "$root/.public-access-open.tmp" "$root/.public-access-open"
  else
    rm -f -- "$root/.public-access-open"
  fi
fi
printf 'Game access: %s (%s)\n' "$mode" "$access_mode"
