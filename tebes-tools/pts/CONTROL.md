# Commander le PTS depuis Windows

Double-cliquer sur `D:\DofusInfinite\PTS-Serveur.bat`, puis choisir :

1. **Démarrer** : active la maintenance, démarre Nginx et le jeu, attend trois contrôles de santé consécutifs puis ouvre l'accès aux joueurs.
2. **Arrêter** : ferme l'accès puis arrête le jeu. Le VPS et Nginx restent disponibles pour l'administration et la page d'information.
3. **Redémarrer** : ferme l'accès, redémarre le jeu puis ouvre après validation.
4. **État** : affiche le jeu, la passerelle, l'accès, la santé de l'API et la version, sans journaux ni données de connexion.
5. **Portail de l'hébergeur** : ouvre le Customer Control Panel netcup dans le navigateur.

Si le PTS est déjà ouvert et sain, **Démarrer** répond « Déjà en marche » après validation,
sans fermer l'accès ni redémarrer le jeu.

Un arrêt du jeu déconnecte les joueurs. Les données persistantes restent sur le VPS.
Arrêter le jeu ne suspend pas la facturation du VPS.

## Connexion

Le BAT appelle `Maintenance\PTS\pts-control.ps1`. Il utilise OpenSSH Windows, la clé
`%USERPROFILE%\.ssh\dofus_infinite_pts_ed25519` et la clé d'hôte déjà enregistrée.
Il ne contient aucun mot de passe. `BatchMode=yes` interdit une demande interactive
d'identifiants et `StrictHostKeyChecking=yes` refuse un hôte inconnu ou dont la clé a changé.

Le paramètre PowerShell `-ServerIp` permet de changer l'adresse si le VPS est remplacé ;
la clé du nouvel hôte doit alors être vérifiée et enregistrée séparément.

```powershell
.\Maintenance\PTS\pts-control.ps1 -Action Status
```

Le BAT active la politique d'exécution uniquement pour son processus PowerShell.
Il ne modifie aucune politique Windows persistante.

## Installation du helper Linux

Installer `pts-control.py` en `/usr/local/sbin/pts-control`, propriétaire root, mode 755.
Le helper importe `/usr/local/sbin/pts-deploy` pour réutiliser sa fonction `healthy()`.
Cette version de `pts-deploy` doit connaître les indicateurs
`publicGateway`, `enLinea`, `base_` et `servicios`.

Les commandes qui changent l'état prennent le même verrou non bloquant
`/opt/dofus-pts/.deploy.lock` que les déploiements et les sauvegardes.
Si le verrou est occupé, elles ne changent aucun service et demandent de réessayer.
`Status` ne modifie pas l'état et indique une opération en cours.

En mode `public-tls`, le démarrage ne rouvre qu'après validation TCP et HTTP loopback
des quatre indicateurs booléens, sur trois échantillons consécutifs.
Un échec laisse l'accès en maintenance. Les diagnostics internes ne sont pas envoyés au menu.

Le contrôleur ne change pas la release, ne restaure pas de base et n'installe pas de mise à jour.
L'option Démarrer rouvre explicitement l'accès après validation, même si la maintenance
avait été fermée volontairement auparavant.
