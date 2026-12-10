# Accès réseau du PTS — note mainteneur

État vérifié le 10 décembre 2026 dans `D:\DofusInfinite\Source`. Paquet PTS préparé depuis le commit `9e10014aaffc7f335fef32b2ed21d3a7015931ce`. Cette note décrit une préparation : elle ne certifie ni la livraison du VPS ni un déploiement ou des tests réseau déjà effectués.

## Première phase : validation avec WireGuard

Le kit prévoit un accès des testeurs par WireGuard, avec les ports applicatifs fermés sur l'interface publique. Les joueurs autorisés utilisent l'adresse VPN du serveur. L'ouverture de l'accès des testeurs intervient après validation de l'application ; une mise à jour conserve une phase de maintenance.

**Ce mode n'est pas encore un PTS public accessible sans VPN.** `JONDO_PUBLIC_BIND=1` permet l'écoute réseau mais n'active aucun chiffrement. Ne pas ouvrir directement les ports applicatifs sur Internet pour supprimer l'étape WireGuard.

Ubuntu 24.04 reste adapté à l'hébergement. La limite décrite ici concerne le transport du launcher et du serveur, pas le système d'exploitation.

## Constats dans le code

Les chemins ci-dessous sont relatifs à `D:\DofusInfinite\Source`.

| Source | Comportement actuel |
|---|---|
| `Jondo.Unity.Launcher/ControlClient.cs` (`Base`, `Pedir`) | URL imposée `http://{ServerHost}:8888` ; requêtes JSON avec jeton de session. |
| `Jondo.Unity.Launcher/LauncherService.cs` (`SignIn`, inscription) | Envoi du nom de compte et de `clave` dans ce canal HTTP. |
| `Jondo.Unity.Launcher/Setup/ClientModSync.cs` (`Prepare`) | Manifeste et paquets de mods demandés avec `UriSchemeHttp`, port 8888. |
| `Jondo.Unity.Launcher/RemoteRelay.cs` | Relais TCP entre deux `NetworkStream`, vers le même port distant. Aucun TLS externe ajouté. |
| `Jondo.Unity.Server/Network/Connection/ConnectionService.cs` | Identification initiale par `TokenIdentification.Token`, puis émission d'un ticket de jeu. Le port 5555 transporte donc aussi des données d'authentification. |
| `Jondo.Unity.Server/Network/ChatServer.cs`, `JondoFix/Class1.cs` | Chat sur 6337 avec certificat auto-signé ; le mod client désactive des validations TLS. Ce mécanisme interne ne garantit pas l'identité d'un serveur public. |
| `Jondo.Unity.Launcher/UI/LauncherPreferences.cs` | `servidor` désigne un hôte/IP. La préférence séparée `web=https://…` ne convertit pas les transports précédents en HTTPS. |

Le relais Windows dessert 5555, 5556, 6337, 8888 et 15881 ; 5556 est un port de compatibilité non nécessaire au client normal. La [documentation réseau du dépôt](../../Source/docs/remote-server.md) explicite la nécessité d'un réseau de confiance ou d'un tunnel chiffré.

## Ouverture publique sans VPN : travail restant

Une évolution du launcher peut conserver les connexions locales du client Dofus et ajouter un transport chiffré entre le PC et le VPS. Elle doit couvrir **les API, les téléchargements de mods et les flux de jeu**, avec validation du certificat distant. Un reverse proxy HTTPS placé uniquement devant 8888 ne suffit pas au code actuel.

La voie envisagée est un endpoint sécurisé explicite dans le launcher, HTTPS pour `ControlClient` et `ClientModSync`, puis TLS externe pour les flux de `RemoteRelay`, terminé par une passerelle sur le VPS. Les listeners applicatifs restent internes. Les numéros de ports, le certificat, son renouvellement et la configuration de la passerelle restent à définir et à tester. **Cette évolution TLS n'est pas implémentée dans le kit actuel.**

Une terminaison TLS locale exige aussi de traiter l'adresse réelle du joueur :

- `HaapiServer.cs` utilise uniquement `req.RemoteEndPoint.Address`, sans traiter `X-Forwarded-For`. `Managers/LoginThrottle.cs` limite les échecs par compte et par IP : 5 tentatives dans une fenêtre de 60 secondes. Présenter tous les joueurs comme `127.0.0.1` ferait partager cette limite.
- `Network/ConnectionGuard.cs` exempte loopback des quotas et délais de connexions non authentifiées. Un relais local naïf neutraliserait ces protections côté jeu.
- Préserver une adresse cliente fiable via un proxy explicitement approuvé, ou appliquer les protections correspondantes à la passerelle. Ne jamais faire confiance à un en-tête d'adresse fourni librement par un client public. Conserver les contrôles de session et de rôle du serveur.

## Critères d'acceptation avant annonce publique

- Un launcher distribué se connecte au PTS sans VPN et sans exposer de mot de passe, jeton ou ticket en clair entre le PC et le VPS.
- Une destination avec certificat non valide, expiré ou pour un autre nom est refusée ; aucun repli silencieux vers HTTP ou TCP non chiffré.
- Inscription, connexion, reconnexion, synchronisation des mods et lancement passent par le transport sécurisé. Les mods restent vérifiés avant chargement.
- Deux postes de test distincts gardent une attribution d'adresse correcte. Les échecs d'un poste n'épuisent pas la limite du second ; la limite par compte reste effective.
- Les connexions sans première trame ou sans authentification restent limitées et expirent derrière la passerelle ; les en-têtes d'adresse forgés sont ignorés.
- Les ports applicatifs bruts restent inaccessibles depuis Internet en IPv4 et IPv6 ; le renouvellement du certificat et un redémarrage du VPS préservent cette configuration.
- Le vrai client valide sélection de personnage, déplacements, chat Windows, combat, quête et récompense ; plusieurs joueurs simultanés sont testés.
- Mise à jour, maintenance et rollback sont vérifiés avec ce transport et une sauvegarde cohérente des bases. Une ouverture de ports ou un test TCP seul ne valide pas ces parcours.
