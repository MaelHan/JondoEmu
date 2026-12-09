# Audit hors client — Scène de ménage, Tournée d’inspection et longues-vues

Date : 9 décembre 2026. Source auditée : worktree `fixes/discord-bugreports-20261209`, base `e995785`, contenu courant au moment de la lecture. Les noms français proviennent du fichier `fr.bin` du client installé et les IDs du catalogue de quêtes, des tables natives importées et du contenu serveur.

Cet audit ne lance aucun client, ne modifie aucune base et ne lance aucun test. Les parcours ci-dessous sont des contrôles à exécuter ultérieurement par le pilote du client. Aucun résultat de test natif n’est revendiqué ici. Aucun changement de code ou de contenu de jeu n’a été nécessaire pour ces trois reports.

## État établi par lecture

| Report | Constat dans la version préparée | Ce qui reste à vérifier en jeu |
| --- | --- | --- |
| Scène de ménage : les plumes ne sont pas proposées à Kerubim | La réponse de remise existe ; elle est filtrée par cinq objectifs préalables et trois objets de quête précis. Le tag Discord « Not a bug » est compatible avec ces conditions. L’état du personnage du report n’est pas connu : le tag ne constitue pas à lui seul une reproduction réussie. | Absence avant les conditions, présence quand elles sont réunies, consommation et fin de quête. |
| Tournée d’inspection : garde de [1,-16] sans combat | Le correctif amont `f5ccdccddd1792fa28ddcde6fe90eaaf7b232a0c` du 5 décembre est présent. Il remet la réponse de combat dans un arbre écrasé par une autre quête. Le chemin actuel rejoint bien la ligne puis la réponse attendues. | Dialogue visible, lancement réel du combat, victoire et reprise après défaite. |
| Longues-vues d’Incarnam inutilisables | Le correctif amont `4b08719cfc669c70d10dfe6068ee45f2567788f6` du 7 décembre est présent. Les deux éléments déclarent leurs sept compétences et leurs sept images. | Sept choix réellement accessibles et images visibles dans le client ; progression de « Vu du ciel ». |

## 1. Scène de ménage — conditions exactes

Quête **1199**, étape **1816**, objectif final **6757**. Kerubim Crépin est le PNJ **1901**, sur la carte intérieure **103548416**, cellule **345** dans `content/npcs/official.json`. Son ouverture **12877** propose la réponse **15374**, libellée **« Lui donner les trois plumes. »**, vers la ligne **13395**.

Cette réponse demande simultanément :

- la quête 1199 active et l’objectif 6757 non encore validé ;
- les objectifs **6752, 6753, 6754, 6755 et 6756 tous validés** ;
- au moins **une unité de chacun des objets 13651, 13652 et 13653** dans l’inventaire compté par `Equipment.HowMany` ;
- l’objectif 6757 révélé par le moteur de quêtes.

Il ne suffit donc pas que le journal mentionne le retour à Kerubim. Les plumes ordinaires de Piou ne satisfont pas la remise. Le contenu ne demande ni kamas ni quantité supplémentaire : `takesCount` vaut 1 par défaut, et `takesAll` énumère ces trois objets.

| Objectif préalable | Action de la version actuelle | Objet obtenu / condition |
| --- | --- | --- |
| 6752 | Dans la mine **188482052**, [1,-17], parler à **Gaztronom 1917**, ligne13370, réponse**15458**, puis gagner contre le monstre**3361**. Combat non limité au solo par la ligne de contenu. | **13651 — Plume de Tofu Ranifftou**, quantité1, donnée par le binding de victoire. |
| 6753 | **Herdegrize 1440**, carte**188746755**, [7,-19] : ligne8897, réponse**15509**, puis ligne13408, réponse**15508**. | Le premier choix exige de porter le livre**12376 — La Plus Grande Aventure de tous les temps**. Le second donne **13652 — Plume de Scribouillard**, quantité1. |
| 6754 | Dans la banque**192415750**, [4,-18], **Essiac d’Engrape 520** : ouverture13403, réponse**15498** ; ligne13404, réponse**15497**. | Valide la visite du banquier ; ne donne pas encore la plume de hibou. |
| 6755 | **Snori Nairb 1088**, carte**191104002**, [4,-18] : réponse**15501** →13406, **15500** →13407, **15499**. | Le premier choix exige6754 fait ; le dernier valide6755. |
| 6756 | Premier étage de la taverne**192413698**, [6,-18] : cliquer le balai, élément**515284**, cellule**261**. | Après6755, donne **13653 — Plume Blanche de Hibou**, quantité1, et valide6756. |

Le lancement de la quête demande le niveau10 au minimum (`PL>9`). Chez Kerubim, la conversation commence par15373 ; le choix15482 sur13393 accepte la quête. Cette condition de lancement n’ajoute pas de condition particulière à la remise d’une quête déjà active.

### Contrôle natif à effectuer

1. Sur un personnage qui a la quête active, observer les objectifs et les trois IDs d’objets avant la remise. S’il manque une plume ou l’un des cinq objectifs, l’absence du choix15374 est le comportement écrit dans le contenu.
2. Après avoir effectué les actions ci-dessus, rouvrir le dialogue du **PNJ1901 sur103548416**. Le choix15374 doit apparaître.
3. Choisir la remise. Vérifier la validation6757, la fin1199 et la disparition d’une unité de chaque plume de quête. La récompense objet cataloguée est **4 Plumes de Piou Vert (6899)** ; ce sont les objets reçus, et non les trois objets demandés.
4. Rouvrir le dialogue après la fin : la remise ne doit plus être offerte.

**Coordonnées de la boutique à ne pas confondre :** le catalogue d’objectif porte un champ explicite `[6,-16]`, alors que la table `MapPositions` et la source `official.json` stockent `[3,-17]` pour l’intérieur103548416. Ce décalage n’a pas été corrigé ici. Le contrôle doit identifier la carte et le PNJ par leurs IDs et relever les coordonnées affichées par le client.

### Preuve dans le code

- `content/npcs/dialogues.json` : bloc1901, ligne12877, réponse15374, `afterObjectives` et `takesAll` ; blocs1917,1440,520,1088 pour les étapes.
- `content/quests/objectives.json` : bindings6752 et6756, gains des plumes.
- `content/fights/npc_fights.json` : PNJ1917/réponse15458/monstre3361.
- `Jondo.Unity.World/Content/NpcDialogueContent.cs`, `DialogueLine.Shows` : quête active, objectif final non fait, chaque préalable fait.
- `Jondo.Unity.Server/Handlers/NpcHandler.cs`, `SeLeOfrece` : filtrage `TakesAll` lorsque l’inventaire est insuffisant, et `NotItsTurnYet`.
- `Jondo.Unity.Tests/Content/played_quest_rows.json`, entrée1199 : conserve explicitement les réponses15373/15374/15482 et les branches de collecte. Le garde-fou de contenu vérifie leur présence ; il ne constitue pas un test de remise dans un vrai client.

## 2. Tournée d’inspection — parcours de contrôle

Quête **1963**, étape **2652**. Condition de lancement : **Conseil de classe 2009 terminé et personnage Féca (PG=1)**. Donneuse : **Allisteria 4338**, carte**188745223**, [4,-15], cellule438.

Pour lancer : ouverture30876 (ou accueil30880), **37288** →31530, **38097** →31531, **38095** →31532, puis **38094**. La quête donne les cinq inspections indépendantes ; l’étape des pious vient après la conversation qui la demande.

| Lieu et cible | Chemin actuel des réponses | Résultat attendu |
| --- | --- | --- |
| **[1,-16], carte188743686, PNJ4351**, cellule276 | Ouverture**31540**, **38109** →**31541**, puis **38108** (« Arracher le journal des mains du mercenaire. »). | Combat **solo** contre**5294**. Victoire : objectif**14149**. En reparlant après la victoire, ouverture**31539**, puis38107. |
| [7,-15], carte188746759, PNJ4352, cellule299 |31561, **38136** →31562, **38139** →31566, **38138**. Alternative actuelle :38135 →31563,38134 →31564,38137. | Objectif**14150**. |
| [3,-18], carte191102978, PNJ4352, cellule344 |31558, **38132** →31559, **38130**. | Combat **solo** contre**5295**. Victoire : objectif**14151**. Dialogue après victoire31556 →38129 →31557 →38128. |
| [1,-21], carte188743681, PNJ4352, cellule298 |31544, **38120**, **38119**, **38118**, **38116** (ou38125), **38115**, **38114**, **38113**. | Objectif**14152**. |
| [7,-21], carte188746753, PNJ4351, cellule318 |31535, **38103** →31536, **38102**, puis combattre un groupe de pious **sur cette carte**. |38102 valide**14153** ; victoire sur au moins un monstre des types**236/489/490/491/492/493**, sur188746753, valide**14160**. Dialogue ensuite31537 →38105 →31538 →38104. |
| Retour Allisteria4338 sur188745223 |Réponse**38099**, « Faire le bilan de votre tournée d’inspection. » →31533. | Objectif**14161**, fin1963 et récompense ; l’offre de la suite « Ça sent le gaz » peut ensuite remplacer l’accueil. |

### Test ciblant précisément le report

Sur [1,-16], ne pas confondre le PNJ4351 de cette carte avec les autres mercenaires partageant le même template. Avec1963 active et14149 non fait, vérifier les deux réponses38109 et38108 dans le dialogue réel. La sélection38108 doit lancer le combat, et non fermer silencieusement le dialogue.

Prévoir une défaite/reprise avant la victoire :14149 doit rester à faire et la même réponse38108 doit encore être accessible. Après victoire, le dialogue31539 doit remplacer le départ du combat. Si la quête2470 est aussi active, le contenu courant donne la priorité aux ouvertures1963 avant l’ouverture2470 : ce cumul constitue un contrôle de non-régression utile de la cause historique.

### Correction et tests déjà présents

Le commit**f5ccdcc** explique que le travail sur une autre quête avait remplacé la conversation du garde, laissant le combat dans `npc_fights.json` sans chemin vers sa réponse. Le contenu courant rétablit les ouvertures31540/31539 et les lignes38109/38108.

`Jondo.Unity.Tests/Content/PlayedQuestContentTests.cs` apporte trois tests de structure :

- `Every_dialogue_fight_is_offered_by_a_reachable_line` ;
- `Every_quest_line_is_still_offered_by_its_npc` ;
- `Every_row_a_played_quest_stands_on_is_still_there`.

L’entrée1963 de `played_quest_rows.json` conserve les ouvertures, réponses et six bindings de progression. Ces tests vérifient la présence et l’accessibilité structurelle ; ils ne démontrent ni le rendu du dialogue ni le combat natif actuel. Aucun test n’a été exécuté dans le cadre de cet audit.

Sources : `datos/quests_3.6.10.10.json`, `content/npcs/dialogues.json`, `content/npcs/spawns.json`, `content/npcs/official.json`, `content/fights/npc_fights.json`, `content/quests/objectives.json`.

## 3. Longues-vues d’Incarnam

Le contenu courant permet les observations même hors quête. Les compétences310–316 portent `ElementActionId=16`, sont visibles côté client et correspondent aux intitulés français ci-dessous. Le pilote doit cliquer le vrai élément sur la carte et choisir l’intitulé affiché ; aucun ID de contrôle d’interface n’est supposé.

| Emplacement | Élément / cellule | Choix français (skill) | Document attendu |
| --- | --- | --- | --- |
| Matu Vuh2887, **[-1,-6], carte154010374** |**489417 /234**, gfx42502 ; PNJ cellule190 |Regarder vers Astrub (**311**) |**442**, Astrub |
| Même longue-vue |489417 |Regarder vers Sufokia (**312**) |**441**, Sufokia |
| Même longue-vue |489417 |Regarder vers l’île de Grobe (**314**) |**443**, île de Grobe (nom anglais de contenu « Nolifis Island ») |
| Même longue-vue |489417 |Regarder vers l’île de Moon (**316**) |**438**, île de Moon |
| Galilea2906, **[-1,1], carte154010113** |**489418 /369**, gfx32525 ; PNJ cellule357 |Regarder vers Sidimote (**310**) |**439**, Sidimote |
| Même longue-vue |489418 |Regarder vers Frigost (**313**) |**440**, Frigost |
| Même longue-vue |489418 |Regarder vers Saharach (**315**) |**444**, Saharach (nom anglais « Ohwymi ») |

Pour chaque choix : l’image doit effectivement s’afficher, pouvoir être fermée et laisser le joueur poursuivre ses interactions. La simple présence des compétences dans une trame serveur ne suffit pas à valider ce report visuel.

### Vérification associée à « Vu du ciel »

Quête **1641**, étape**2261**, après la fin de1640. Ternette Nhin2905 la donne sur**154010371[-1,-3]**, cellule361 ; ses réponses de lancement sont24944 (ligne20817) ou24948 (ligne20819), selon la branche de conversation.

1. Chez Matu Vuh2887 sur154010374, choisir**24957** (« Dire que c’est Ternette qui vous envoie. »), puis24956/24955 pour terminer la conversation. La première réponse valide**9823**. Utiliser ensuite une vue de l’élément489417 doit valider**9824**.
2. Chez Galilea2906 sur154010113, choisir**24963**, puis24962 pour terminer la conversation. La première réponse valide**9825**. Utiliser ensuite une vue de489418 doit valider**9826**.
3. Revenir à Ternette pour l’objectif final**9827**. Les deux clics de longue-vue exigent respectivement9823 et9825 déjà faits. Un usage hors quête ouvre bien une image, mais ne valide pas une quête absente.

Le traitement courant dans `InteractiveActionHandler.UseAsync` reconnaît les instances propres aux vues, envoie le début d’usage (`iwn`), ouvre le document (`kkt`), puis appelle `Quests.OnInteractiveUsedAsync`. Le correctif n’oublie donc pas le chemin de progression de la quête.

### Couverture de tests existante et limite

`Jondo.Unity.Tests/World/IncarnamSpyglassTests.cs` contient :

- deux cas de `Each_sight_is_its_skill_and_its_picture`, couvrant les **sept mappings** et rejetant l’index suivant ;
- deux cas de `The_telescope_is_declared_with_its_sights`, vérifiant les compétences distinctes annoncées et une seule présence de l’élément ; **ces cas retournent sans assertions finales si les données de carte ou d’élément manquent**, point à contrôler dans la sortie du test ;
- deux cas de `Looking_through_opens_the_place` : Moon (316/438) et Frigost (313/440), avec vérification d’`iwn`, `kkt` et `DocumentOpen`.

Les tests de flux ne passent pas par un vrai client Unity et ne contrôlent pas le rendu des sept images ni les objectifs9824/9826 d’une quête active. Les contrôles natifs ci-dessus complètent ces limites. Aucun test de cette classe n’a été relancé par cet audit.

Sources : `content/world/readables.json`, `datos/interactive_elements.json`, `content/quests/objectives.json`, `content/npcs/dialogues.json`, `content/npcs/official.json`, `Jondo.Unity.Server/Managers/Readables.cs`, `Jondo.Unity.Server/Handlers/InteractiveActionHandler.cs`, `Jondo.Unity.Server/Network/MapInteractiveMessages.cs`, table native importée `Skills`, traductions locales du client.
