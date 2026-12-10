#!/usr/bin/env bash
# Activate a previously reviewed gateway-capable release, in maintenance.
set -euo pipefail
[[ $EUID == 0 && $# == 2 ]] || { echo 'Usage: sudo bash pts-public-activate.sh hostname exact-source-sha'; exit 1; }
domain=$1
expected_sha=$2
here="$(cd "$(dirname "$0")" && pwd)"
root=/opt/dofus-pts
[[ -f "$root/public-domain" && "$(cat "$root/public-domain")" == "$domain" ]] || { echo 'Prepare the certificate for this domain first'; exit 1; }
[[ "$expected_sha" =~ ^[0-9a-f]{40}$ ]] || { echo 'Expected a full source commit'; exit 1; }
python3 - "$expected_sha" <<'PY'
import json, pathlib, sys
record=json.loads(pathlib.Path('/opt/dofus-pts/current/.pts-release.json').read_text())
if record['source_commit'] != sys.argv[1]:
    raise SystemExit('Installed source commit differs from the reviewed gateway build')
PY
for name in pts-access.sh nginx-pts-public-http.conf.in nginx-pts-stream.conf.in nginx-pts-proxy.conf dofus-pts-public.conf; do
  [[ -f "$here/$name" ]] || { echo "Missing file: $name"; exit 1; }
done
[[ -n "$SSH_CONNECTION" ]] || { echo 'Run through the verified SSH connection to select its maintainer address'; exit 1; }
admin_ip="$(printf '%s' "$SSH_CONNECTION" | cut -d' ' -f1)"
python3 - "$admin_ip" <<'PY'
import ipaddress, sys
raw=sys.argv[1]
a=ipaddress.ip_address(raw)
if '%' in raw or not a.is_global or a.is_multicast or (a.version == 6 and a.ipv4_mapped is not None):
    raise SystemExit('SSH maintainer address is not a global unicast IP')
PY
bash -n "$here/pts-access.sh"
pts-access close
install -m 755 "$here/pts-access.sh" /usr/local/sbin/pts-access
umask 077
printf 'public-tls\n' > "$root/access-mode"
printf '%s\n' "$admin_ip" > "$root/admin-public-ip"
pts-access close
# Any following failure keeps the old public gate closed. Never reopen automatically.
trap 'code=$?; pts-access close || systemctl stop dofus-pts.service; exit "$code"' ERR
install -d -m 755 /etc/systemd/system/dofus-pts.service.d
install -m 644 "$here/dofus-pts-public.conf" /etc/systemd/system/dofus-pts.service.d/20-public-gateway.conf
systemctl daemon-reload
systemctl restart dofus-pts.service
python3 - "$admin_ip" <<'PY'
import ipaddress, json, subprocess, sys, time, urllib.request
ip=sys.argv[1]
end=time.monotonic()+150
ports={5555,5556,6337,8888,15881}
seen=set()
while time.monotonic()<end:
    try:
        request=urllib.request.Request('http://127.0.0.1:8888/api/estado', headers={'X-Real-IP':ip})
        with urllib.request.urlopen(request, timeout=3) as response:
            data=json.load(response)
        seen=set()
        for line in subprocess.check_output(['ss','-H','-ltn'],text=True).splitlines():
            local=line.split()[3]
            address,port=local.rsplit(':',1)
            if int(port) in ports:
                if not ipaddress.ip_address(address.strip('[]')).is_loopback:
                    raise SystemExit('A backend game port is not restricted to loopback')
                if address == '127.0.0.1':
                    seen.add(int(port))
        if data.get('publicGateway') is True and data.get('enLinea') is True and data.get('base_') is True and data.get('servicios') is True and seen == ports:
            break
    except Exception:
        pass
    time.sleep(2)
else:
    raise SystemExit('Gateway did not become healthy; missing IPv4 backend ports: '+str(sorted(ports-seen)))
print('Reviewed source running in strict loopback gateway mode; all five backend listeners verified.')
PY
install -d -m 755 /etc/nginx/streams-enabled /etc/nginx/snippets
python3 - "$admin_ip" <<'PY'
import ipaddress, pathlib, sys
ip=ipaddress.ip_address(sys.argv[1])
path=pathlib.Path('/etc/nginx/dofus-pts-admin.conf')
path.write_text(str(ip)+('/32' if ip.version==4 else '/128')+' 1;\n')
path.chmod(0o600)
main=pathlib.Path('/etc/nginx/nginx.conf')
line='include /etc/nginx/streams-enabled/*.conf;'
data=main.read_text()
if line not in data:
    original=pathlib.Path('/root/dofus-pts-nginx-before-gateway.conf')
    if not original.exists():
        original.write_text(data)
        original.chmod(0o600)
    main.write_text(data+'\n# Dofus Infinite PTS TCP TLS gateways\n'+line+'\n')
PY
install -m 644 "$here/nginx-pts-stream.conf.in" /etc/nginx/streams-enabled/dofus-pts.conf
install -m 644 "$here/nginx-pts-proxy.conf" /etc/nginx/snippets/dofus-pts-proxy.conf
sed "s/@HOST@/$domain/g" "$here/nginx-pts-public-http.conf.in" > /etc/nginx/sites-available/dofus-pts
nginx -t
systemctl reload nginx
# The independent nft guard remains closed to testers.
ufw allow 15555/tcp
ufw allow 15556/tcp
ufw allow 16337/tcp
ufw allow 15882/tcp
pts-access close
echo 'Public TLS gateway installed in maintenance; only the verified SSH peer may test game access.'
echo 'The public HTTPS maintenance page and ACME renewal remain available.'
