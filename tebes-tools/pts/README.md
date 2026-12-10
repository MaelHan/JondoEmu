# Dofus Infinite — exploitation du PTS

État de référence : **10 décembre 2026**. Le VPS netcup sous **Ubuntu 24.04 LTS x86_64** est installé ; le serveur, le transport TLS, les sauvegardes et leur copie sur Thragg fonctionnent. **Le PTS est disponible.** Le client natif a validé la création d'un compte et d'un personnage, l'entrée sur Tal Kasha, le tutoriel Ganymède et l'entrée en combat contre le Poutch Céleste.

| Élément | Configuration |
|---|---|
| Adresse publique | <https://v2202612477912576572.luckysrv.de/> |
| VPS | `62.83.157.68` — 4 vCPU, 8 Go RAM, 128 Go SSD |
| Transport | API HTTPS 443 ; streams TLS 15555, 15556, 16337 et 15882 |
| Application | Backends en loopback uniquement ; mode `public-tls` |
| Retours de bugs | [Issues GitHub activées](https://github.com/MaelHan/JondoEmu/issues) |

La page HTTPS reste consultable en maintenance. Les API de jeu et les streams sont alors réservés à l'adresse du mainteneur configurée sur le VPS. Le launcher fourni est préconfiguré pour le PTS en TLS, sans VPN ni adresse de serveur à modifier. Architecture et preuves : [PUBLIC-ACCESS.md](PUBLIC-ACCESS.md).

**Version actuellement publiée : `pts-20261210-ohwymi-cec6a77aa2b2`**, incluant Ohwymi / Saharach à **36/36**. Les 8 566 tests automatisés et les 20 contrôles de connexion ont réussi. Le [bilan du déploiement](../../docs/pts-ohwymi-deployment-20261210.md) précise les vérifications du VPS et le périmètre des tests natifs.

## Rejoindre le PTS

[Télécharger le kit Windows](https://v2202612477912576572.luckysrv.de/downloads/DofusInfinite-PTS-20261210-ohwymi-cec6a77aa2b2-win-x64.zip), le décompresser puis ouvrir `DofusInfinite-PTS\Lancer-PTS.cmd`. Le kit ne contient pas le jeu complet : un client Dofus compatible avec MelonLoader déjà installé est requis. S'il n'est pas détecté, sélectionner son `Dofus.exe` dans l'onglet **OPTIONS** du launcher. Voir le [guide joueur](GUIDE-JOUEUR-PTS.md).

Créer un compte PTS ou se connecter, lancer le jeu et choisir **Tal Kasha**. Le launcher possède déjà la bonne destination ; aucune IP ni configuration réseau n'est à saisir. La progression de ce serveur de test peut être réinitialisée.

## Mettre à jour une release en deux commandes

Depuis `D:\DofusInfinite\Maintenance\PTS`, remplacer `SHA40` par le commit complet revu et `VERSION` par un identifiant neuf, identique dans les deux commandes, par exemple `pts-AAAAMMJJ-SHA12`.

```powershell
.\build-pts-release.ps1 -Repository D:\DofusInfinite\Source -SourceCommit SHA40 -Version VERSION -ClientReferences D:\DofusInfinite\Dofus\Client -IncludeWindowsLauncher -ReleaseRepository MaelHan/JondoEmu
.\pts-remote.ps1 -Action Deploy -ServerIp 62.83.157.68 -SourceSha SHA40 -Manifest .\dist\VERSION\manifest-linux-x64.json
```

Le builder exporte les objets Git du commit demandé dans un dossier isolé, compile les modules, le serveur Linux et le launcher Windows, exécute les barrières de tests et vérifie le manifeste SHA-256. Les modifications non commitées et les bases de développement sont exclues. Les références du client sont lues sans modifier son installation. Prérequis et sorties : [BUILD-RELEASE.md](BUILD-RELEASE.md).

Le déploiement vérifie le paquet, ferme l'accès, arrête proprement le jeu, sauvegarde les données, change la release active et contrôle le redémarrage. Le helper utilise la clé SSH dédiée et un hôte déjà vérifié ; le manifeste du sous-dossier de version est passé explicitement. Il ne publie pas automatiquement une release GitHub.

**Toute nouvelle version doit conserver le transport TLS du launcher et le mode gateway du serveur.** En mode `public-tls`, le déployeur exige, en plus des écoutes TCP, une réponse locale `/api/estado` avec `publicGateway`, `enLinea`, `base_` et `servicios` tous à `true`, sur trois contrôles consécutifs. Un ancien serveur ignorant le gateway ne franchit pas cette vérification.

Un démarrage raté déclenche le retour à la release précédente et à son snapshot. Après un déploiement réussi comme après un rollback, **l'accès reste en maintenance**. Distribuer le launcher Windows de la même release après validation.

## Valider, ouvrir, fermer

Contrôle réseau depuis Thragg, sans compte ni essai de mot de passe :

```powershell
.\pts-verify-public.ps1 -Hostname v2202612477912576572.luckysrv.de -ServerIp 62.83.157.68
.\pts-remote.ps1 -Action Status -ServerIp 62.83.157.68
```

Le vérificateur contrôle la confiance TLS système, le hostname, le refus d'un mauvais hostname, les ports bruts, la page, le health gateway et les routes sensibles non publiées. Son rapport JSON est conservé dans `validation-temp`. La preuve du 10 décembre a réussi **23 contrôles sur 23**, depuis l'adresse admin de Thragg en IPv4 ; elle ne remplace pas un essai de joueur non administrateur.

**Validation native effectuée :** inscription, création de personnage, entrée sur Tal Kasha, tutoriel Ganymède et entrée en combat contre le Poutch Céleste. Pour chaque prochaine release, refaire les parcours nécessaires avec son launcher, puis compléter les essais de reconnexion, chat, quêtes et progression. Les sondes réseau seules ne valident pas ces parcours.

Après cette validation :

```powershell
.\pts-remote.ps1 -Action Open -ServerIp 62.83.157.68
# Maintenance :
.\pts-remote.ps1 -Action Close -ServerIp 62.83.157.68
```

Sur le VPS, les équivalents sont `sudo pts-access open`, `close` et `status`. Le mode et les marqueurs `.access-open` / `.public-access-open` sont gérés par ce script ; le service `dofus-pts-access` réapplique l'état au démarrage. L'autorisation réseau du mainteneur ne donne aucun rôle dans le jeu.

## Sauvegardes et copie automatique

- **VPS : 05:00–05:10, heure de Paris.** Le minuteur `dofus-pts-backup.timer` crée une archive cohérente de `bases` et `config`, serveur arrêté, puis contrôle son redémarrage. Un accès auparavant ouvert est rétabli après réussite ; une maintenance déjà en cours reste fermée.
- **Thragg : 05:25, heure de Paris.** La tâche `DofusInfinite-PTS-Backup` est **enregistrée et testée avec résultat 0**. Elle exécute `pts-backup-sync.ps1`, récupère le dernier instantané terminé par SSH/SCP et vérifie les SHA-256 de l'archive et de ses métadonnées.
- La tâche Windows fonctionne sans fenêtre, avec le compte interactif et des droits limités. **Thragg doit être réveillé et la session Windows du mainteneur ouverte.** `StartWhenAvailable` permet un rattrapage lorsque les conditions le permettent ; le PC n'est pas une destination disponible en permanence.

Les copies sont dans `Maintenance\PTS\backups` ; le dernier état est `backups\sync-status.json` et les journaux sont dans `backups\sync-logs`. Le kit et les sauvegardes sont protégés par les ACL utilisateur/SYSTEM/Administrateurs. Les archives contiennent des données de compte et de configuration et restent hors Git.

Sauvegarde ou copie à la demande :

```powershell
.\pts-remote.ps1 -Action Backup -ServerIp 62.83.157.68
.\pts-backup-sync.ps1 -ServerIp 62.83.157.68
```

Rétention VPS : **7 archives quotidiennes et 5 avant déploiement**, avec protection du snapshot de la dernière transaction. Les copies locales, les anciennes releases et les états d'échec ne sont pas supprimés automatiquement. Le verrou du déployeur évite les sauvegardes simultanées avec une release. Un rollback manuel après ouverture doit associer la version à son snapshot ; il peut retirer la progression postérieure à celui-ci.

## Organisation et diagnostic

| Emplacement | Usage |
|---|---|
| `/opt/dofus-pts/releases/<version>` et `current` | Releases vérifiées et lien actif ; provenance dans `.pts-release.json` |
| `/opt/dofus-pts/shared/{bases,config,logs,bundle}` | Données persistantes de l'utilisateur `dofuspts` |
| `/opt/dofus-pts/backups` | Archives privées et sidecars SHA-256 |
| `/opt/dofus-pts/last-deployment.json` | Phase de la dernière transaction |
| `/opt/dofus-pts/failed-releases` | Releases écartées pour diagnostic |
| `%USERPROFILE%\.ssh\dofus_infinite_pts_ed25519` | Clé privée de gestion, conservée hors du kit |
| `dist/<version>` | Paquets et manifests produits par le builder |

```bash
sudo systemctl status dofus-pts nginx dofus-pts-access --no-pager
sudo journalctl -u dofus-pts -n 100 --no-pager
sudo systemctl list-timers dofus-pts-backup.timer certbot.timer
sudo journalctl -u dofus-pts-backup.service -n 50 --no-pager
sudo pts-access status
```

Le certificat Let's Encrypt est géré par **`certbot.timer`**, avec validation de la configuration puis rechargement de Nginx après renouvellement. Un essai `certbot --dry-run` a réussi le 10 décembre 2026, avec rechargement Nginx validé. La page et le challenge ACME restent disponibles en maintenance.

La garde nftables bloque les ports applicatifs bruts en IPv4 et IPv6. En cas d'erreur de règles ou de marqueurs, elle tente une fermeture sans exception admin, retire les marqueurs et arrête le jeu avec vérification de son état. Si nécessaire, elle force l'arrêt du seul service de jeu. **Nginx et la page 443 restent actifs.** Si la fermeture réseau et l'arrêt du jeu sont tous deux impossibles, une erreur critique l'indique explicitement ; aucun faux succès n'est annoncé. Examiner cette erreur avant toute réouverture.

Après une transaction interrompue, conserver la maintenance et examiner `last-deployment.json`, `current`, les snapshots et les journaux. Surveiller l'espace disque ; les traces applicatives disposent de rotations internes, complétées par logrotate et journald.

## Vérification du kit et remontée des bugs

Tests isolés sous Linux, sans démarrer de jeu ni modifier un vrai pare-feu :

```bash
python3 -B -m unittest -v test_package.py test_operations.py test_access.py
bash -n bootstrap.sh pts-access.sh pts-peer.sh pts-public-prepare.sh pts-public-activate.sh
```

Le builder possède aussi `test_release_builder.py`. Les tests d'accès couvrent les erreurs nft, écritures/déplacements de marqueurs, arrêts de secours, reprise au démarrage et compatibilité WireGuard. Les scripts `bootstrap.sh`, `pts-public-prepare.sh` et `pts-public-activate.sh` servent au provisionnement d'une nouvelle instance ; les releases courantes passent par le builder et le déployeur.

Les joueurs peuvent signaler un bug sur **<https://github.com/MaelHan/JondoEmu/issues>**. Utiliser [bug-report.md](bug-report.md) : version/commit PTS, étapes, résultat attendu et observé, personnage/carte/quête pertinents, capture ou extrait de journal anonymisé. Retirer les mots de passe, jetons et données personnelles des pièces jointes.

## Raccourcis installés sur Thragg

Dans `D:\DofusInfinite` :

- **`PTS-Serveur.bat`** ouvre le menu pour démarrer, arrêter, redémarrer le serveur sur le VPS et afficher son état. Une nouvelle demande de démarrage laisse un serveur déjà ouvert et sain en marche.
- **`Jouer-PTS.bat`** ouvre le launcher PTS installé dans `PTS-Joueurs`, avec son adresse HTTPS et son profil séparé. Fermer les autres launchers Jondo avant de l'utiliser.

Le launcher standard installé dans `C:\Program Files\JondoEmu` ne contient pas les adaptations HTTPS de cette version du PTS. Saisir l'adresse du PTS dans cette ancienne version ne suffit pas. La révision r2 du kit explique ce conflit si un autre launcher est déjà ouvert.

Le kit ne comprend pas le jeu ni MelonLoader. Le client compatible déjà installé doit être sélectionné dans **OPTIONS** ; le launcher mémorise ce choix. Garder le launcher ouvert pendant la partie.

## Page publique multilingue

Le portail PTS utilise les illustrations DOFUS, les titres Rowdies et le texte Lexend, avec les fichiers servis localement. Les joueurs choisissent Français, English ou Español ; leur choix est mémorisé. Liens directs : [français](https://v2202612477912576572.luckysrv.de/?lang=fr), [anglais](https://v2202612477912576572.luckysrv.de/?lang=en) et [espagnol](https://v2202612477912576572.luckysrv.de/?lang=es).

Le téléchargement pointe vers le kit Windows r2. Les étapes de connexion et le formulaire GitHub prérempli sont traduits. Le site et ses assets se trouvent dans [pts-index.html](pts-index.html), [pts-i18n.js](pts-i18n.js) et [web-assets](web-assets/) ; la provenance des visuels et les licences des polices figurent dans ce dernier dossier. Ces fichiers font partie du kit de provisionnement pour les prochaines installations.
