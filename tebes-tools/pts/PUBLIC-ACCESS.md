# Accès public du PTS — note mainteneur

**Transport public et client natif validés le 10 décembre 2026. PTS disponible.** Le serveur à choisir dans le jeu est **TalKasha**.

Endpoint : <https://v2202612477912576572.luckysrv.de/> — VPS `62.83.157.68`, Ubuntu 24.04 LTS. Le mode actif est `public-tls`. Le transport public ne nécessite pas de VPN ; il exige le launcher TLS compatible. WireGuard reste un mode distinct du kit, pas une condition d'accès à ce transport.

## Chemins réseau installés

| Connexion publique | Backend du VPS | Fonction |
|---|---|---|
| HTTPS 443 | `127.0.0.1:8888` | API autorisées, configuration et téléchargement des mods |
| TLS 15555 | `127.0.0.1:5555` | Authentification/connexion |
| TLS 15556 | `127.0.0.1:5556` | Compatibilité du proxy de jeu |
| TLS 16337 | `127.0.0.1:6337` | Chat, avec son protocole interne conservé |
| TLS 15882 | `127.0.0.1:15881` | Relais Zaap/RPC |
| HTTP 80 | Nginx | Challenge ACME et redirection vers HTTPS |

Le launcher utilise HTTPS pour `ControlClient` et `ClientModSync`, et un transport TLS validé pour les flux de `RemoteRelay`. Les connexions locales attendues par le client Dofus restent locales ; le certificat et le hostname du VPS sont vérifiés sur le trajet Internet.

Le service possède `JONDO_PUBLIC_BIND=0` et `JONDO_TRUSTED_GATEWAY=1`. Les cinq backends ont été vérifiés en loopback. Les ports bruts **5555, 5556, 6337, 8888 et 15881 ne sont pas ouverts sur Internet** ; nftables les bloque également. Les écoutes TLS et leurs règles sont définies dans `nginx-pts-stream.conf.in`, l'allowlist HTTP dans `nginx-pts-public-http.conf.in` et `nginx-pts-proxy.conf`.

## Adresse réelle et protections applicatives

Nginx transmet **PROXY v1** aux quatre backends TCP. `Network/TrustedProxy.cs` accepte ce préambule uniquement depuis un transport loopback, avec une limite de 108 octets et 3 secondes. Un préambule absent, tronqué ou invalide est refusé ; il n'existe pas de repli implicite vers une connexion locale.

Pour HTTP, Nginx remplace `X-Real-IP` par l'adresse de son pair TCP et efface `X-Forwarded-For` / `Forwarded` fournis par le client. `HaapiServer.cs` ne fait confiance à cette attribution que depuis loopback avec le mode gateway activé.

L'adresse transmise sert aux quotas, délais et limites d'authentification. Une adresse transférée égale à loopback ne bénéficie pas de l'exemption locale de `ConnectionGuard.cs`. Les contrôles de session et de rôle restent nécessaires ; l'IP admin de maintenance ne confère pas de droits de jeu.

L'allowlist Nginx expose uniquement les routes nécessaires. Les routes sensibles non publiées, dont `/api/registro`, `/api/conectados`, `/api/presos`, `/api/niveles-monstruos` et `/api/test/logs`, retournent 404. Les routes `/api/test*` sont aussi refusées par l'application en mode gateway.

## Maintenance, reboot et erreurs

`pts-access close` retire `.access-open` et `.public-access-open`. Les streams TLS sont alors limités à l'adresse admin globale/unicast configurée ; les routes HTTP de jeu rendent 503 aux autres adresses. **La page publique HTTPS reste accessible : 443 n'est jamais bloqué par la garde nft.**

`pts-access open` autorise les streams et publie les marqueurs. UFW autorise les quatre ports TLS ; la table nft dédiée conserve la décision d'ouverture/maintenance. `dofus-pts-access.service` réapplique au démarrage l'état désiré par `.access-open`. La sauvegarde quotidienne ferme puis ne rétablit l'accès que si le serveur était actif/ouvert et si son redémarrage est sain.

Les fichiers `/opt/dofus-pts/admin-public-ip` et `/etc/nginx/dofus-pts-admin.conf` doivent désigner le même mainteneur ; leurs valeurs restent dans la configuration opérateur, hors de cette documentation. Le mode et les marqueurs sont gérés par le kit.

`status` est en lecture seule. Les marqueurs temporaires sont préparés avant l'ouverture nft. Une erreur d'application ou de persistance déclenche une fermeture de secours sans exception admin, le retrait des marqueurs et l'arrêt vérifié du jeu, forcé si nécessaire. Si nft et systemd échouent tous deux, le script signale que l'accès peut rester ouvert et retourne une erreur. Il ne déclare pas une fermeture non confirmée et ne coupe pas Nginx.

## Certificat, preuve et prochaines releases

Le certificat Let's Encrypt est installé pour le hostname ci-dessus. **`certbot.timer` assure son renouvellement**, avec `nginx -t` puis rechargement de Nginx. L'essai de renouvellement à blanc du 10 décembre 2026 et le rechargement Nginx ont réussi. Garder le DNS et le challenge ACME cohérents avec cette instance.

Le 10 décembre, `pts-verify-public.ps1` a réussi **23 contrôles sur 23** depuis Thragg vers l'IPv4 du VPS : TLS 1.3 avec validation système sur 443 et les quatre streams ; mauvais hostname refusé sur chacun ; cinq ports bruts inaccessibles ; page 200 ; health 200 avec `publicGateway=true` ; cinq routes admin/QA à 404. Aucun compte ni mot de passe n'a été utilisé. Rapport : `validation-temp/network-proof-20261210T023017644Z.json`. Cette preuve est celle du chemin réseau depuis le mainteneur, pas d'un parcours de jeu complet.

Pour chaque release, conserver les changements gateway du serveur et TLS du launcher. Le déployeur contrôle `publicGateway`, `enLinea`, `base_` et `servicios`, en plus des ports TCP. Il conserve la maintenance après déploiement ; relancer la preuve réseau et vérifier les binds avant l'essai natif. La procédure de construction/déploiement en deux commandes et les sauvegardes sont dans [README.md](README.md).

**Validation native effectuée :** création d'un compte public et d'un personnage, entrée sur TalKasha, tutoriel Ganymède et entrée en combat contre le Poutch Céleste. Les essais de quêtes, récompenses, reconnexions prolongées et jeu à plusieurs continuent pendant le PTS. Le kit Windows publié fournit le launcher préconfiguré, sans jeu complet ni compte fourni ; un client compatible déjà installé reste nécessaire.
