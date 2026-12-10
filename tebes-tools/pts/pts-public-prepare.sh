#!/usr/bin/env bash
# Provision the public certificate and maintenance page only; no game routes.
set -euo pipefail
[[ $EUID == 0 && $# == 1 ]] || { echo 'Usage: sudo bash pts-public-prepare.sh hostname'; exit 1; }
domain=$1
here="$(cd "$(dirname "$0")" && pwd)"
python3 - "$domain" <<'PY'
import ipaddress, json, re, socket, subprocess, sys
name = sys.argv[1]
if len(name) > 253 or not all(re.fullmatch(r'[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?', p) for p in name.split('.')) or '.' not in name:
    raise SystemExit('Expected an ASCII DNS hostname')
resolved = {row[4][0] for row in socket.getaddrinfo(name, 80, socket.AF_INET)}
interfaces = json.loads(subprocess.check_output(['ip', '-j', 'address']))
assigned = {a['local'] for i in interfaces for a in i.get('addr_info', []) if a['family']=='inet'}
if not resolved.intersection(assigned):
    raise SystemExit('Hostname does not point to an IPv4 assigned to this VPS')
PY
for name in pts-index.html pts-i18n.js nginx-pts-acme.conf.in nginx-pts-web.conf.in; do
  [[ -f "$here/$name" ]] || { echo "Missing file: $name"; exit 1; }
done
for name in dofus-logo.webp hero.webp scene-secondary.webp texture.jpg title-bold.ttf text.ttf; do
  [[ -f "$here/web-assets/$name" ]] || { echo "Missing web asset: $name"; exit 1; }
done
[[ -d /opt/dofus-pts/shared ]] || { echo 'Install the PTS base kit first'; exit 1; }
if [[ -f /opt/dofus-pts/public-domain ]]; then
  [[ "$(cat /opt/dofus-pts/public-domain)" == "$domain" ]] || { echo 'A different domain is already configured'; exit 1; }
fi
apt-get update
DEBIAN_FRONTEND=noninteractive apt-get install -y nginx libnginx-mod-stream certbot
install -d -m 755 /var/www/dofus-pts-public /var/www/dofus-pts-public/.well-known/acme-challenge
# Provision a complete web bundle on a new installation. Never overwrite a
# newer page, script or artwork when this certificate setup is run again.
if [[ ! -e /var/www/dofus-pts-public/index.html ]]; then
  install -d -m 755 /var/www/dofus-pts-public/assets/pts
  while IFS= read -r -d '' asset; do
    install -m 644 "$asset" /var/www/dofus-pts-public/assets/pts/
  done < <(find "$here/web-assets" -maxdepth 1 -type f -print0)
  install -m 644 "$here/pts-i18n.js" /var/www/dofus-pts-public/pts-i18n.js
  install -m 644 "$here/pts-index.html" /var/www/dofus-pts-public/index.html
else
  echo 'Existing public web bundle preserved.'
fi
if [[ -L /etc/nginx/sites-enabled/default && "$(readlink -f /etc/nginx/sites-enabled/default)" == /etc/nginx/sites-available/default ]]; then
  rm /etc/nginx/sites-enabled/default
fi
sed "s/@HOST@/$domain/g" "$here/nginx-pts-acme.conf.in" > /etc/nginx/sites-available/dofus-pts
ln -sfn /etc/nginx/sites-available/dofus-pts /etc/nginx/sites-enabled/dofus-pts
nginx -t
systemctl enable --now nginx
systemctl reload nginx
ufw allow 80/tcp
if [[ ! -f /etc/letsencrypt/live/dofus-pts/fullchain.pem ]]; then
  certbot certonly --non-interactive --agree-tos --register-unsafely-without-email \
    --webroot -w /var/www/dofus-pts-public --staging --cert-name dofus-pts-staging -d "$domain"
  certbot certonly --non-interactive --agree-tos --register-unsafely-without-email \
    --webroot -w /var/www/dofus-pts-public --cert-name dofus-pts -d "$domain" \
    --deploy-hook 'nginx -t && systemctl reload nginx'
  certbot delete --non-interactive --cert-name dofus-pts-staging
fi
sed "s/@HOST@/$domain/g" "$here/nginx-pts-web.conf.in" > /etc/nginx/sites-available/dofus-pts
nginx -t
systemctl reload nginx
ufw allow 443/tcp
systemctl enable --now certbot.timer
umask 077
printf '%s\n' "$domain" > /opt/dofus-pts/public-domain
openssl x509 -in /etc/letsencrypt/live/dofus-pts/fullchain.pem -noout -subject -issuer -dates
echo 'HTTPS maintenance page ready. No game routes or public game ports have been enabled.'
