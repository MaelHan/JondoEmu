# Menu du serveur local

`Serveur-Local.bat` est installé à la racine du projet : `D:\DofusInfinite\Serveur-Local.bat`, à côté de `PTS-Serveur.bat`.

Double-cliquer dessus donne accès à quatre actions : démarrer, arrêter, redémarrer et consulter l'état. L'option 0 ferme seulement le menu. L'arrêt ou le redémarrage déconnecte les personnages présents sur le serveur local.

Le fichier délègue les commandes au contrôleur existant `Dofus\Dofus.bat` : `server`, `stop` et `status`. Un redémarrage lance `server` uniquement si `stop` a réussi. Le contrôleur conserve ses vérifications de chemin, PID, heure de démarrage, ports, API et mutex. Son arrêt passe par l'évènement natif `Local\JondoEmuServidor.Stop` ; le menu ne force pas la terminaison du processus.

Le menu ne modifie ni les réglages réseau ni les profils client et n'appelle aucune commande du VPS. Pour réinstaller cette copie, placer le BAT dans le dossier qui contient `Dofus\Dofus.bat`.

Commandes utilisables depuis un terminal :

```bat
Serveur-Local.bat start
Serveur-Local.bat stop
Serveur-Local.bat restart
Serveur-Local.bat status
Serveur-Local.bat --help
```

Validation du 10 décembre 2026 : `--help` et `status` ont réussi. Le serveur principal a été reconnu comme prêt, avec le même PID et la même heure de démarrage avant et après les vérifications. Aucun arrêt ou redémarrage réel n'a été déclenché pendant cette installation afin de préserver la session locale en cours.
