#!/usr/bin/env bash
# Register a tester's public key; their private key never leaves their PC.
set -euo pipefail
[[ $EUID -eq 0 ]] || { echo 'Use sudo'; exit 1; }
[[ $# -ge 2 && $# -le 3 ]] || { echo 'Usage: pts-peer add PUBLIC_KEY 2-254 | pts-peer remove PUBLIC_KEY'; exit 1; }
action=$1
key=$2
[[ $key =~ ^[A-Za-z0-9+/]{43}=$ ]] || { echo 'Invalid WireGuard public key'; exit 1; }
exec 9>/run/lock/dofus-pts-peer.lock
flock -x 9
if [[ "$action" == add && $# == 3 ]]; then
  octet=$3
  [[ $octet =~ ^[1-9][0-9]{0,2}$ ]] && (( octet >= 2 && octet <= 254 )) || { echo 'Choose 2-254'; exit 1; }
  addr="10.77.42.$octet/32"
  if wg show wg0 peers | grep -Fxq "$key"; then echo 'Key already enrolled'; exit 1; fi
  if wg show wg0 allowed-ips | grep -Fwq "$addr"; then echo 'IP already allocated'; exit 1; fi
  wg set wg0 peer "$key" allowed-ips "$addr"
  wg-quick save wg0
  chmod 600 /etc/wireguard/wg0.conf
  printf 'Assigned address: %s\nServer public key: ' "$addr"
  wg show wg0 public-key
  echo 'Client AllowedIPs = 10.77.42.1/32; PersistentKeepalive = 25'
elif [[ "$action" == remove && $# == 2 ]]; then
  wg set wg0 peer "$key" remove
  wg-quick save wg0
  chmod 600 /etc/wireguard/wg0.conf
else
  echo 'Usage: pts-peer add PUBLIC_KEY 2-254 | pts-peer remove PUBLIC_KEY'; exit 1
fi
