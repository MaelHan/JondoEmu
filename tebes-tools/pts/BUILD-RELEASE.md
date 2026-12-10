# Construire une release PTS depuis un commit précis

`build-pts-release.ps1` construit le serveur Linux et ses modules depuis un export Git isolé. Il ne lit aucune base de l'installation de développement, ne démarre aucun jeu et ne publie aucune release. Les fichiers modifiés ou non suivis du dépôt de travail sont exclus.

## Prérequis

- Windows PowerShell 5.1 ou PowerShell récent, Git, Python 3 et SDK .NET 10.
- Le commit complet de 40 caractères déjà présent dans le dépôt local.
- Un client Dofus compatible possédant les références MelonLoader et les DLL générées dans `MelonLoader/Il2CppAssemblies`. Ce dossier est utilisé en lecture seule. Ses DLL sont hachées avant et après compilation.
- Ces fichiers voisins : `build-pts-release.ps1`, `package-pts-release.py` et `pts-deploy.py`.

Exemple pour la machine de développement (remplacer les trois valeurs en majuscules) :

```powershell
& D:\DofusInfinite\Maintenance\PTS\build-pts-release.ps1 `
  -Repository D:\DofusInfinite\Source `
  -SourceCommit SHA_COMPLET_40_CARACTERES `
  -Version pts-AAAAMMJJ-SHA12 `
  -ClientReferences D:\DofusInfinite\Dofus\Client `
  -IncludeWindowsLauncher `
  -ReleaseRepository PROPRIETAIRE/DEPOT_DU_FORK
```

Le dépôt de releases est obligatoire pour le launcher Windows : cela évite d'incorporer par accident l'upstream comme source de mises à jour. Le script ne pousse ni branche ni tag et ne crée aucune release sur GitHub.

## Ce que la commande vérifie

1. Elle crée un dossier neuf et exporte uniquement les objets du commit demandé, avec les fins de ligne Git d'origine. Les symlinks et chemins non sûrs sont refusés.
2. Elle reconstruit une base de tests `world.db` depuis le `datos/world.zip` du commit, puis contrôle son intégrité SQLite. Aucun ancien WAL ou fichier de la base active n'est réutilisé.
3. Elle compile JondoFix, JondoModLoader, JondoOpenWorld, Heroes et Headhunters, puis publie le serveur `linux-x64`. `SkipRootDeploy=true` et `SkipModDeploy=true` sont toujours passés.
4. La barrière de publication du dépôt exécute les quatre suites générales/protocoles/serveur. Les suites Heroes et Headhunters sont exécutées également. Aucun commutateur ne permet de sauter ces tests dans ce script.
5. Les modules serveur sont assemblés depuis ce même export. Si demandé, le launcher Windows autonome est publié depuis le même commit.
6. Tous les fichiers suivis du snapshot sont comparés aux blobs Git. Le ZIP serveur contient uniquement `JondoEmu/`, les binaires, modules et données distribuables, sans `bases/`, `config/` ou `logs/`.
7. Chaque fichier et l'archive reçoivent un SHA-256 dans le manifeste, puis l'archive est relue. Le vérificateur indépendant `pts-deploy.py --check-package` doit accepter le résultat avant sa copie dans le dossier final.

Par défaut, un kit installé dans `Maintenance/PTS` place les releases sous `Maintenance/PTS/dist/<version>/` et conserve sources isolées, journaux et caches sous `Maintenance/PTS-build/`. Dans un dépôt Git, les sorties sont placées à côté du dépôt pour éviter toute écriture dans le worktree. `-BuildDirectory` et `-OutputDirectory` permettent de choisir d'autres dossiers **neufs**, hors dépôt et hors client.

## Livrables

- `JondoEmu-<version>-linux-x64.zip` et `manifest-linux-x64.json`.
- Si demandé : `Jondo-Launcher-<version>-win-x64.exe` et `manifest-launcher-win-x64.json`.
- Provenance du commit, des références client, résultats des étapes, vérification du snapshot et résumé de construction.

Le serveur reste dépendant de **Microsoft.NETCore.App 10.0 et Microsoft.AspNetCore.App 10.0**. Le launcher Windows publié transporte son runtime.

Une compilation vérifiée ne remplace pas le démarrage Linux et la connexion réelle d'un client. Ces deux validations restent indiquées comme non effectuées dans les métadonnées jusqu'au contrôle sur le PTS. Les environnements de construction sont conservés en cas d'échec ; une nouvelle tentative reçoit un nouveau dossier. Ne recopier une ancienne base de tests ni des fichiers WAL dans ce dossier.

## Installation sur le VPS

Après transfert du ZIP et du manifeste vérifiés, utiliser la commande de déploiement du kit avec la même version et le même SHA complet :

```bash
sudo pts-deploy --version VERSION --source-sha SHA40 \
  --package /chemin/JondoEmu-VERSION-linux-x64.zip \
  --manifest /chemin/manifest-linux-x64.json
```

La configuration opérateur, les bases et les sauvegardes sont gérées par le déployeur. Le constructeur ne s'y connecte jamais.

## Tests rapides du constructeur

```powershell
py -3 D:\DofusInfinite\Maintenance\PTS\test_release_builder.py
```

Ces tests utilisent des dépôts Git, une base SQLite et des binaires factices temporaires : ils vérifient l'exclusion du worktree modifié, les fins de ligne, les sommes, les permissions et les refus de fichiers mutables ou de barrières échouées. Ils ne lancent pas les exécutables factices et ne constituent pas un test du jeu.
