# Dofus Infinite — kit PTS

Préparé le 10 décembre 2026 pour un VPS netcup 1000 G12.5 en Europe : 4 vCPU, 8 Go de RAM, 128 Go SSD, Ubuntu 24.04 LTS x86_64. **Ce dossier prépare l'installation ; sa présence ne signifie pas que le VPS est installé ou ouvert.** Aucune base ni configuration du serveur Windows de développement n'est transférée.

Source : <https://github.com/MaelHan/JondoEmu>. Première livraison prévue au commit `9e10014aaffc7f335fef32b2ed21d3a7015931ce`, version `pts-20261210-9e10014aaffc`. Il n'existait pas de release publiée du fork lors de la préparation. Un paquet Linux construit depuis ce commit convient pour la première installation ; les futurs tags publiés sont également pris en charge.

Le kit assure l'installation du runtime, le service, le déploiement, la maintenance et les sauvegardes. La validation du vrai client et l'accès public sans VPN restent des étapes distinctes. Lire [Accès public et transport](PUBLIC-ACCESS.md).

## Organisation

| Emplacement VPS | Contenu |
|---|---|
| `/opt/dofus-pts/releases/<version>` | Fichiers vérifiés du serveur, détenus par root |
| `/opt/dofus-pts/current` | Lien vers la version active |
| `/opt/dofus-pts/shared/bases`, `config`, `logs` | Données persistantes, détenues par `dofuspts` |
| `/opt/dofus-pts/shared/bundle` | Extraction éventuelle des composants .NET |
| `/opt/dofus-pts/backups` | Archives privées et métadonnées SHA-256 |
| `/opt/dofus-pts/failed-releases` | Versions écartées après échec, conservées pour diagnostic |
| `/opt/dofus-pts/last-deployment.json` | Journal de la dernière transaction de déploiement |

La clé SSH de Thragg est référencée par le helper à `%USERPROFILE%\.ssh\dofus_infinite_pts_ed25519`. Sa clé privée reste dans ce dossier protégé ; elle ne doit jamais être ajoutée au kit, à Git ou aux archives.

## Première installation — administrateur

1. Attendre la livraison et l'adresse IP du VPS dans le compte netcup. Installer Ubuntu 24.04 x86_64 et autoriser la clé SSH publique dédiée. Vérifier l'empreinte de la clé **du serveur SSH** via la console de l'hébergeur avant la première connexion et conserver une console de secours. Le helper refuse les hôtes SSH inconnus ; il n'accepte pas automatiquement une empreinte.
2. Copier `bootstrap.sh`, `pts-deploy.py`, `pts-access.sh`, `pts-peer.sh`, les quatre fichiers `dofus-pts*.service` / `.timer` et `dofus-pts.logrotate` dans un dossier privé du VPS. Conserver des fins de ligne LF pour les scripts Linux.
3. Sur ce VPS neuf, depuis le dossier copié :

   ```bash
   sudo bash bootstrap.sh --fresh-vps 22
   ```

   Adapter `22` au port SSH réellement utilisé. Garder la session ouverte pendant la vérification du pare-feu. Le bootstrap refuse de s'exécuter sur un serveur PTS déjà installé ; les mises à jour utilisent le déployeur.

Le bootstrap installe **`aspnetcore-runtime-10.0`**, qui apporte les runtimes ASP.NET Core et .NET nécessaires au paquet Linux framework-dependent. Il crée un utilisateur sans connexion, protège les répertoires, installe WireGuard et les unités systemd, active le minuteur de sauvegarde et ferme l'accès au jeu. Il n'installe et ne démarre aucune release du jeu.

### Première livraison locale

Le dossier `dist` contient le ZIP Linux et `manifest-linux-x64.json`, produits par la construction isolée. Le manifeste doit annoncer la version, `platform: linux-x64`, le nom `full` du ZIP, le commit complet `source_commit`, et tous les fichiers par chemin relatif sous `JondoEmu/`, taille et SHA-256. Le champ `archive_sha256` est contrôlé lorsqu'il est présent. Les répertoires `bases`, `config`, `logs`, les liens et `.pts-release.json` sont refusés dans le paquet.

Vérification seule sur Thragg, avec Python 3.11 ou supérieur :

```powershell
py -3 .\pts-deploy.py --check-package --version pts-20261210-9e10014aaffc --source-sha 9e10014aaffc7f335fef32b2ed21d3a7015931ce --package .\dist\JondoEmu-pts-20261210-9e10014aaffc-linux-x64.zip --manifest .\dist\manifest-linux-x64.json
```

Installation ou mise à jour en une commande, après vérification de l'hôte SSH :

```powershell
.\pts-remote.ps1 -Action Deploy -ServerIp <IP_DU_VPS> -SourceSha 9e10014aaffc7f335fef32b2ed21d3a7015931ce
```

Le helper utilise le manifeste de `dist` par défaut, vérifie le paquet localement, transfère ses deux fichiers dans un dossier temporaire privé, lance la vérification et le déploiement sur le VPS, puis supprime uniquement ces deux fichiers temporaires. Il utilise SSH/SCP sous le compte root avec la clé dédiée. Aucune IP ni aucun secret n'est intégré au script. `-SshPort`, `-Manifest`, `-Package` et `-IdentityFile` permettent de préciser les chemins nécessaires. Il ne modifie aucune stratégie PowerShell de la machine.

Commande Linux équivalente, après transfert des deux fichiers :

```bash
sudo pts-deploy --version pts-20261210-9e10014aaffc --source-sha 9e10014aaffc7f335fef32b2ed21d3a7015931ce --package /chemin/JondoEmu-pts-20261210-9e10014aaffc-linux-x64.zip --manifest /chemin/manifest-linux-x64.json
```

Les chemins d'exemple doivent être remplacés par les chemins réels. Le commit attendu provient de la construction validée ; un manifeste et ses empreintes assurent la cohérence du paquet, ils ne prouvent pas à eux seuls qui l'a construit.

### Futures releases GitHub

Une fois un tag et ses assets Linux publiés dans **ce fork** :

```bash
sudo pts-deploy vX.Y.Z --source-sha <COMMIT_COMPLET_ATTENDU>
```

Le déployeur exige le tag précis, le ZIP `JondoEmu-vX.Y.Z-linux-x64.zip` et `manifest-linux-x64.json`. Il contrôle les tailles, les chemins, les empreintes des fichiers, le digest GitHub lorsqu'il est fourni, et la correspondance avec le commit du tag. Il n'installe pas automatiquement « latest ». Une release Windows/launcher compatible doit également être préparée pour les testeurs.

## Ce que fait chaque déploiement

1. Vérifier puis préparer le paquet pendant que l'ancienne version fonctionne.
2. Fermer l'accès des testeurs, arrêter le service proprement et contrôler les SQLite.
3. Sauvegarder ensemble `bases` et `config`, serveur arrêté, y compris d'éventuels fichiers WAL ; vérifier l'archive et enregistrer son SHA-256.
4. Changer atomiquement le lien `current`, démarrer le service et contrôler les quatre ports TCP sur loopback pendant trois passages consécutifs.
5. **Rester en maintenance après succès**, pour laisser l'administrateur valider le vrai client.

Si le démarrage échoue, l'ancienne version et son instantané de données sont restaurés. Les données de l'essai raté et son répertoire de release sont conservés à part. La même version vérifiée peut ensuite être réessayée. Une version portant le même identifiant mais un autre contenu est refusée : utiliser un nouvel identifiant.

Un arrêt brutal du VPS ou un `SIGKILL` peut interrompre cette transaction. Une tentative identifiée comme inachevée n'est pas déclarée installée silencieusement : conserver la maintenance et examiner `last-deployment.json`, le lien `current`, le snapshot et le service avant récupération. Ce kit ne prétend pas résoudre automatiquement toutes les coupures à chaque instruction de restauration.

## Validation et ouverture

Contrôles administrateur :

```bash
sudo systemctl status dofus-pts --no-pager
sudo journalctl -u dofus-pts -n 100 --no-pager
sudo pts-access status
sudo systemctl list-timers dofus-pts-backup.timer
```

Valider avec le vrai client : inscription, connexion, création de personnage, entrée dans le monde, combat, quête et récompense. Examiner les comptes initialisés et les rôles staff dans la base PTS ; ne pas supposer qu'une documentation ancienne décrit les comptes effectivement créés. Vérifier l'absence de clé de test active. Les contrôles TCP automatiques prouvent seulement que des services écoutent.

Pendant la maintenance, seuls le loopback et, si configurée, une adresse WireGuard d'administrateur sont autorisés. Pour réserver le premier client WireGuard au mainteneur :

```bash
printf '10.77.42.2\n' | sudo tee /opt/dofus-pts/admin-ip >/dev/null
sudo pts-access close
```

Cette adresse doit avoir été attribuée à sa vraie clé publique par `pts-peer`. À défaut, utiliser des tunnels SSH locaux pour la validation. Le fichier `admin-ip` ne donne aucun droit dans le jeu ; il permet uniquement d'atteindre les ports pendant la maintenance.

Après validation :

```bash
sudo pts-access open
# Pour fermer à nouveau :
sudo pts-access close
```

Ou depuis Thragg : `.\pts-remote.ps1 -Action Open -ServerIp <IP_DU_VPS>` / `-Action Close` / `-Action Status`.

La garde nftables dédiée ferme les ports de jeu publics IPv4 **et** IPv6, même en présence d'une ancienne règle UFW trop large. `open` autorise uniquement les connexions reçues sur `wg0`, de `10.77.42.0/24` vers `10.77.42.1`, sur TCP 5555, 6337, 8888 et 15881. Le port 5556 reste fermé. Les règles UFW laissent également passer le port SSH choisi et UDP 51820 pour WireGuard. Les règles réelles et leur persistance doivent être vérifiées sur le VPS avant d'inviter des testeurs.

## Accès des testeurs

Installer WireGuard depuis <https://www.wireguard.com/install/>. Chaque testeur crée sa clé privée sur son PC et transmet uniquement sa **clé publique** au mainteneur. Attribuer une adresse unique ; réserver `.2` au mainteneur si utilisée ci-dessus.

```bash
sudo pts-peer add CLE_PUBLIQUE_DU_TESTEUR 3
# Révocation :
sudo pts-peer remove CLE_PUBLIQUE_DU_TESTEUR
```

Configuration WireGuard du testeur :

```ini
[Interface]
PrivateKey = <clé créée et conservée sur son PC>
Address = 10.77.42.3/32
[Peer]
PublicKey = <clé publique du VPS affichée par pts-peer>
Endpoint = <IP_DU_VPS>:51820
AllowedIPs = 10.77.42.1/32
PersistentKeepalive = 25
```

Le tunnel route uniquement l'adresse du serveur de jeu. Le launcher compatible doit viser `10.77.42.1` et le dépôt de mise à jour du fork. Créer un compte PTS dédié. Cette première phase permet des tests protégés ; l'ouverture sans VPN nécessite encore le chantier décrit dans [Accès public et transport](PUBLIC-ACCESS.md).

## Sauvegardes et journaux

Le minuteur déclenche une sauvegarde quotidienne vers **05:00–05:10, heure de Paris**, avec rattrapage après une extinction. Elle entraîne une courte maintenance : fermeture des connexions, arrêt du serveur, archive cohérente, redémarrage, contrôle TCP. Si l'accès était ouvert et le serveur actif, l'accès WireGuard est rétabli après réussite ; une maintenance déjà en cours reste fermée. En cas d'échec de sauvegarde, le script tente de redémarrer le service et garde l'accès fermé pour examen. Le verrou commun empêche de superposer sauvegarde et déploiement.

Rétention : les 7 dernières archives quotidiennes et les 5 dernières archives avant déploiement. L'instantané référencé par la dernière transaction est toujours protégé, même s'il est plus ancien. Les répertoires de données et de releases ratées restent disponibles pour diagnostic et doivent être nettoyés après examen ; les anciennes releases ne sont pas supprimées automatiquement. Les contrôles d'espace disque bloquent une opération si la marge de 512 Mio n'est pas disponible, mais ne remplacent pas la surveillance de la croissance des données.

```bash
sudo pts-deploy --backup
sudo journalctl -u dofus-pts-backup.service -n 50 --no-pager
sudo du -sh /opt/dofus-pts/{backups,releases,failed-releases,shared}
```

Récupération d'une copie vérifiée sur Thragg, à la demande :

```powershell
.\pts-remote.ps1 -Action FetchBackup -ServerIp <IP_DU_VPS>
```

Ce helper télécharge le dernier instantané terminé et ses métadonnées, contrôle le SHA-256, puis le place dans `Maintenance\PTS\backups`, protégé par des ACL Windows utilisateur/SYSTEM/Administrateurs. Le transfert est chiffré par SSH. **Aucune copie automatique hors VPS ni chiffrement de cette archive au repos n'est configuré par ce kit.** Il faut compléter cette stratégie lorsque le VPS sera accessible. Aucune tâche Windows n'est créée avant attribution de son IP.

`emulator_debug.log`, `gameserver_traffic.log` et `activity.jsonl` disposent déjà de leur rotation interne. Le fichier logrotate du kit cible uniquement `emulator_console.log` et `simulated_players.log`, écrits par ouverture/fermeture à chaque ajout : contrôle quotidien, seuil de taille 20 Mio, 7 rotations et compression différée. Le seuil est évalué lors du passage de logrotate, pas en continu. Les journaux du service restent également consultables dans journald.

Un retour manuel à une ancienne version après un déploiement réussi nécessite un choix explicite de la version **et** de son snapshot compatible ; restaurer un ancien snapshot peut supprimer la progression acquise depuis. Le rollback automatique couvre l'échec de démarrage avant réouverture aux joueurs.

## Vérification du kit

Sur Linux en environnement temporaire :

```bash
python3 -m unittest -v test_package.py test_operations.py
bash -n bootstrap.sh pts-access.sh pts-peer.sh
```

Les 23 tests couvrent les paquets invalides, la provenance, les permissions, le rollback SQLite et WAL, le premier essai raté puis la reprise, l'échec de sauvegarde et la rétention. Ils utilisent de vrais fichiers temporaires SQLite/tar et des commandes systemd/réseau simulées. Les 10 tests de `test_package.py` sont également exécutables sur Windows. Aucun test du kit ne démarre Jondo. Le helper PowerShell se vérifie syntaxiquement avec le parseur PowerShell sans lancer de connexion.

À vérifier après livraison sur Ubuntu : disponibilité des deux runtimes .NET 10, unités systemd, règles nftables/UFW, vraie connexion WireGuard, vraie restauration et client du jeu. Les tests scratch ne remplacent pas ces contrôles sur le VPS.

## Retours de bugs

Un ticket doit inclure la version PTS, les étapes de reproduction, le résultat attendu/obtenu, la classe/niveau, la carte ou quête concernée, et une capture ou un extrait de journal anonymisé. Un modèle [bug-report.md](bug-report.md) est fourni. Le canal public de remontée (dépôt GitHub ou forum Discord) doit être choisi et ouvert séparément ; ce kit n'envoie aucun message et ne crée pas de service externe.

Référence runtime Ubuntu : <https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu-install?tabs=dotnet10>. Référence isolation systemd : <https://www.freedesktop.org/software/systemd/man/latest/systemd.exec.html>.
