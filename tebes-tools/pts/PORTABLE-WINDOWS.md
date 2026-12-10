# Préparer le kit Windows du PTS

Le kit distribue un lanceur autonome et les deux modules de démarrage. Il ne distribue pas Dofus ni MelonLoader. Il se connecte au PTS public configuré dans le script, conserve son profil hors du dossier extrait et utilise une installation du jeu déjà compatible.

## Sources à conserver ensemble

- `build-pts-release.ps1`, `package-pts-release.py` et `BUILD-RELEASE.md` : compilation depuis un commit complet et isolé.
- `package-pts-portable.py` : assemblage du ZIP joueurs depuis cette compilation.
- `test-portable-guard.ps1` : sept contrôles ciblés du refus d'un autre launcher, sans démarrage ni accès au profil.
- `portable-templates/Lancer-PTS.ps1.in`, `Lancer-PTS.cmd.in` et `LIRE-MOI.txt.in` : scripts et notice distribués.
- `inspect-dotnet-bundle.py` : inspection en lecture seule du bundle .NET Windows, sans lancer l'application.
- `GUIDE-JOUEUR-PTS.md` : texte prêt à envoyer pour la version actuellement publiée.

Le worktree Git de livraison est `D:\DofusInfinite\Maintenance\PTS-review\tebes-tools\pts`. La copie opérationnelle est `D:\DofusInfinite\Maintenance\PTS`. Les modèles n'incluent aucune préférence personnelle ni aucun identifiant.

## Une nouvelle version

Construire d'abord le commit choisi avec `build-pts-release.ps1 -IncludeWindowsLauncher -ReleaseRepository MaelHan/JondoEmu`, selon `BUILD-RELEASE.md`. La compilation fournit les manifestes Linux et Windows, ainsi que les modules issus du même snapshot.

Puis lancer l'assembleur. Les trois variables ci-dessous désignent la nouvelle compilation ; choisir des dossiers et une version encore inutilisés :

```powershell
$ptsSourceSha = 'SHA_COMPLET_40_CARACTERES'
$ptsVersion = 'pts-AAAAMMJJ-SHA12'
$ptsBuildRoot = 'D:\DofusInfinite\Maintenance\PTS-build\DOSSIER_DU_BUILD'
$ptsReleaseDir = "D:\DofusInfinite\Maintenance\PTS\dist\$ptsVersion"
$ptsKitDir = "D:\DofusInfinite\Maintenance\PTS\portable\$ptsVersion\DofusInfinite-PTS"

py -3 D:\DofusInfinite\Maintenance\PTS\package-pts-portable.py `
  --build-root $ptsBuildRoot `
  --release-directory $ptsReleaseDir `
  --kit-directory $ptsKitDir `
  --version $ptsVersion `
  --source-sha $ptsSourceSha `
  --endpoint https://v2202612477912576572.luckysrv.de `
  --archive-name "DofusInfinite-$ptsVersion-win-x64.zip"
```

Le script ne reconstruit aucun binaire et ne publie rien. Il compare les versions, le SHA du commit et les empreintes des binaires aux manifestes du build. Il refuse de remplacer un ZIP existant ou un fichier du kit dont le contenu diffère. Les dates des entrées ZIP sont fixes pour rendre l'assemblage reproductible avec les mêmes entrées et le même environnement de compression.

## Contenu exact du ZIP

Le dossier racine `DofusInfinite-PTS/` contient seulement :

1. `.jondo-root`
2. `Jondo Emulator Launcher.exe`
3. `JondoFix/JondoFix.dll`
4. `JondoModLoader/JondoModLoader.dll`
5. `Lancer-PTS.ps1`
6. `Lancer-PTS.cmd`
7. `LIRE-MOI.txt`
8. `release.json`

Cette liste est explicite. Même si le kit a déjà servi à un test natif, les logs, caches et profils ne sont pas aspirés dans le ZIP. Les liens de fichiers sont refusés. L'assembleur relit le ZIP, vérifie son CRC et toutes les tailles/empreintes, puis produit `manifest-pts-windows.json` (ou `manifest-pts-windows-rN.json` pour une révision supérieure à 1) avec le SHA-256 de l'archive.

## Premier lancement et profil

Le joueur extrait tout le ZIP, ferme les autres lanceurs Jondo puis ouvre `Lancer-PTS.cmd`. L'adresse HTTPS et le français sont déjà préparés ; aucun fichier de configuration à éditer.

Le profil est `%LOCALAPPDATA%\DofusInfinite\PTS`. Au premier lancement, le script le crée. Aux lancements suivants, il préserve les comptes mémorisés, leur clé locale et le chemin du client. Le profil demeure hors du ZIP et survit à son extraction dans un autre dossier. La langue n'est initialisée que lorsqu'elle est absente ; l'adresse du PTS est imposée à chaque lancement.

Si le client n'est pas trouvé, l'onglet **OPTIONS** propose, dans la carte du client, **Dofus.exe est introuvable — indique où il est**. Cliquer sur cette ligne ouvre **Où est le client Dofus ?** ; sélectionner le `Dofus.exe` compatible déjà installé avec MelonLoader. La sélection est conservée. Le kit ne fournit ni ne télécharge automatiquement le jeu ou MelonLoader au démarrage.

L'isolation concerne le profil du lanceur. Les modules et données de l'installation du jeu sélectionnée restent ceux de ce dossier de jeu ; une installation réservée au PTS facilite les tests.

Le point d'entrée impose le mode portable grâce à `.jondo-root` et au chemin de l'émulateur. Aucune release GitHub n'est installée automatiquement. Les modules demandés par le serveur sont synchronisés ; une modification du lanceur exige un nouveau kit.

## Options opérateur du point d'entrée

`Lancer-PTS.ps1 -ClientExecutable CHEMIN_DOFUS_EXE` préconfigure un client existant. `-PrepareOnly` prépare le profil et s'arrête sans lancer le launcher. `-Minimized` demande une fenêtre réduite. Le jeu démarre uniquement après l'action de l'utilisateur dans le launcher.

La correction PowerShell 5.1 de remplacement atomique utilise `[NullString]::Value`, et non `$null`, comme troisième argument de `[IO.File]::Replace`. Conserver cette forme pour les lancements suivants.

## Diffusion

Après validation, transférer le ZIP versionné et son manifeste dans `/var/www/dofus-pts-public/downloads/`, comparer les SHA-256 côté serveur et vérifier le téléchargement HTTPS. Actualiser le lien exact de la page et du guide joueur. Ne pas joindre de profil de test.

Version applicative publiée au 10 décembre 2026 : `pts-20261210-tls-c731cbaffc8b`, commit applicatif `c731cbaffc8b7005662b0783703369bba5799c70`, révision du packaging **r2**.

- ZIP : `DofusInfinite-PTS-20261210-tls-c731cbaffc8b-r2-win-x64.zip`.
- Taille : 54 771 388 octets.
- SHA-256 : `ded6406369c3f40febd30e0500f670cf4d2bc4d0d542bff7cb2d515828365ded`.
- Build : 8 442 tests réussis, zéro échec et zéro ignoré, d'après les trois journaux de tests conservés sous `PTS-build/c731cbaffc8b/logs/`.

## Révision r2 du packaging : conflit avec un ancien launcher

Un launcher Jondo déjà ouvert utilise le même mutex Windows que le kit PTS. Ouvrir le kit pouvait donc réactiver l'ancien launcher installé dans Program Files, qui ne prend pas en charge ce profil HTTPS.

Le script r2 vérifie les processus Jondo de la même session Windows **avant d'écrire le profil ou de lancer l'application**. Une instance provenant d'un autre dossier bloque avec son PID, son chemin et une demande claire de fermeture. Aucun processus n'est arrêté. Une instance du même kit reste activable normalement ; une autre session Windows est ignorée. Un chemin inaccessible bloque avec le PID au lieu de supposer qu'il s'agit du bon kit. `-PrepareOnly` reste disponible sans démarrage.

La révision r2 modifie les scripts, la notice et les métadonnées ; elle réutilise exactement les binaires c731 validés. Le commit `source_commit` identifie l'application. `packaging_revision: 2` identifie cette révision de distribution. Aucune recompilation ni relance de la suite applicative n'a été nécessaire.

Pour réassembler une révision de packaging, conserver les paramètres du build applicatif et fournir :

```powershell
--packaging-revision 2
--archive-name DofusInfinite-PTS-20261210-tls-c731cbaffc8b-r2-win-x64.zip
```

Ces arguments s'ajoutent à l'appel complet de l'assembleur ; utiliser un **nouveau dossier de kit**, par exemple `portable/pts-20261210-tls-c731cbaffc8b-r2/DofusInfinite-PTS`. L'assembleur écrit `manifest-pts-windows-r2.json`. L'ancien ZIP et son manifeste restent inchangés.

Les sept contrôles de `test-portable-guard.ps1` couvrent absence d'instance, même kit, casse du chemin, ancien launcher, autre session, chemin inaccessible et mélange de processus. Ils chargent seulement la fonction de contrôle. Le passage du vrai launcher ouvert depuis `D:\DofusInfinite\PTS-Joueurs` a également été vérifié sans l'exécuter à nouveau.

La copie stable `D:\DofusInfinite\PTS-Joueurs` a reçu uniquement `Lancer-PTS.ps1`, `Lancer-PTS.cmd`, `LIRE-MOI.txt` et `release.json`. Son EXE c731 en cours d'exécution et son profil n'ont pas été modifiés.
