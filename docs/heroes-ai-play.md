# Jeu automatique des compagnons

Dans **Mode Héros** (`Ctrl + Tab`), le bouton **Enable AI play** en haut à droite
active le jeu automatique des compagnons connectés. La case, la couleur et
l’indicateur **ON / OFF** reflètent la réponse du serveur. Aucun droit
administrateur n’est nécessaire.

## Comportement

- Le réglage est **désactivé par défaut** et enregistré **par compte**. Il survit
  aux reconnexions, au redémarrage du serveur et au changement de personnage joué.
- Le personnage principal reste joué par une personne. Seuls ses héros attachés,
  appartenant au même compte, sont admissibles ; leurs invocations contrôlées le
  sont aussi. Le maître et ses propres invocations restent hors de ce mécanisme.
- Le **passage automatique du tour (AutoPass)** d’un héros reste prioritaire :
  activer l’IA ne remplace pas ce choix individuel.
- Le bouton fonctionne pendant un combat. L’activation peut prendre effet sur
  le tour en cours d’un compagnon admissible. La désactivation arrête l’IA au
  prochain point d’action, après l’action déjà engagée ; elle ne termine pas le
  tour du joueur.
- Déconnecter un héros, changer de maître ou terminer le combat retire
  l’admissibilité correspondante. Une réponse de bouton devenue périmée après
  un changement de personnage est ignorée et le groupe est actualisé.

Pendant l’enregistrement, le bouton est temporairement désactivé. Si la
sauvegarde échoue, l’état précédent est conservé et un message invite à
réessayer. Un serveur sans cette capacité affiche **N/A** et une explication
au survol.

## Actions et limites

Le serveur réutilise le planificateur tactique natif `MonsterTactics.PlanTurn`.
Les déplacements, sorts et fins de tour passent par les actions de combat
ordinaires (`WalkAsync`, `CastAsync`, `PassTurnOfAsync`), avec leurs validations.
Le tour, le maître, l’appartenance au groupe et le réglage sont revérifiés avant
chaque action. Les verrous sont relâchés entre les actions.

Les pouvoirs d?administration et de debug sont exclus des choix de l?IA, m?me
sur un compte administrateur. Les sorts communs doivent ?tre r?ellement appris
par le h?ros ; les capacit?s pr?t?es normalement par un objet, une invocation,
une incarnation ou le combat restent disponibles. Le grimoire manuel ne change pas.

Les choix restent heuristiques : le mode ne garantit ni une rotation optimale
pour chaque classe, ni une stratégie de donjon, ni l’exploitation complète des
combinaisons de placement et d’invocation. Il n’automatise pas le déplacement
hors combat, le lancement d’un combat ou les choix du maître.

Les bornes actuelles sont **12 tentatives par acteur et par tour**, **250 ms par
calcul de plan**, **1 500 ms cumulés de calcul** et un **budget de boucle de
15 secondes**. Les 250 ms constituent un budget coopératif vérifié entre les
nœuds du planificateur, pas une interruption stricte du calcul. Atteindre
1 500 ms empêche un nouveau calcul, mais un plan encore valide peut continuer.
Les tentatives et le calcul cumulé ne sont pas remis à zéro par OFF/ON pendant
le même tour ; un sort refusé n’y est pas retenté.

Le budget de boucle ne garantit pas la durée d’une action native déjà commencée.
En fin de traitement, l’IA peut se repositionner puis passer le tour, uniquement
si elle reste activée et si le même compagnon est admissible. **OFF n’effectue
jamais cette passe finale.** En cas d’exception, les commandes manuelles et
l’horloge normale du combat restent disponibles. Les invocations déjà autonomes
conservent leur comportement natif.

## Compatibilité et contrat

Mettre à jour ensemble le **serveur hôte**, le **module serveur Heroes** et
le **module client Heroes.dll**. Le nouveau contrat de combat et la route
n’existent pas dans les versions précédentes.

| Route authentifiée | Contrat |
| --- | --- |
| `POST /api/heroes/list` | Ajoute `aiPlayAvailable` et `aiPlayEnabled`. Leur absence vaut `false` côté client. |
| `POST /api/heroes/ai-play` | Corps : `enabled` booléen et `masterId` du maître courant. Succès : `{ "aiPlayEnabled": true/false }`. |

Le serveur refuse un corps invalide (`400`), un maître périmé ou un compte hors
jeu (`409`), et signale une erreur de persistance (`500`). L’authentification
habituelle reste requise. Le client attend la confirmation et actualise ensuite
la liste ; un seul changement peut être en attente.

## Stockage et déploiement PTS

Le module stocke les comptes ayant activé l’IA dans
`mods/data/heroes/ai-play.json`, sous son `DataDirectory`. L’écriture remplace le
fichier à partir d’un fichier temporaire ; une erreur conserve le réglage
précédent. Si le fichier est absent ou illisible au démarrage, l’IA reste
initialement désactivée.

Sur le PTS, chaque release relie `mods/data` à
`/opt/dofus-pts/shared/config/mod-data`. Les préférences sont donc séparées des
binaires et incluses dans les sauvegardes/restaurations de `shared/config`.
Le dossier persistant doit être un vrai dossier, avec le propriétaire et le
groupe de `shared/config` ; le déploiement le crée en `0750` s’il manque.
Le service peut y écrire grâce au périmètre persistant autorisé par systemd.

Les archives de release ne doivent contenir **aucun `mods/data`**, même vide :
le vérificateur les refuse. Pour restaurer manuellement une sauvegarde
antérieure à cette organisation, vérifier avant redémarrage que la cible
`shared/config/mod-data` existe avec les mêmes droits ; un lien de release
vers une cible absente ne suffit pas.

Implémentation : `ModSources/Heroes/HeroesMod.cs`,
`ModSources/Heroes.Server/HeroGroups.AiPlay.cs`,
`ModSources/Heroes.Server/HeroesMod.AiPlay.cs`,
`Jondo.Unity.Server/Handlers/FightCompanionAutomation.cs` et
`tebes-tools/pts/pts-deploy.py`.
