# Audit natif des marqueurs de PNJ — 9 décembre 2026

## Décision

Le rafraîchissement supplémentaire des acteurs permanents proposé pendant l’audit a été retiré. Le client installé traite déjà `NpcsMapQuestStatusUpdateEvent` (`iom`) comme un remplacement des marqueurs de quête des PNJ de la carte courante, en plus de son usage pour l’index de zone. L’hypothèse selon laquelle seuls les messages d’apparition pouvaient modifier le point d’interrogation était trop restrictive.

`CriterionActors.cs` et `BrotherhoodQuestNpcVisibilityTests.cs` restent identiques à l’amont `4167c93`. Le correctif amont `4634138ae81f96a54fcb59f46c587b2cd995229c`, qui empêche une seconde annonce depuis `ComesInAsync` quand le changement de quête vient déjà d’afficher le PNJ, est conservé. Le correctif amont `87dc6be32d23efb307b99eab120c4927456f547f`, qui inclut les objectifs en texte libre accomplis par une réponse dans `InProgressWith`, est également conservé.

## Méthode et périmètre

Analyse statique des fichiers du client installé sous `D:\DofusInfinite\Dofus\Client` : `GameAssembly.dll`, `Dofus_Data\il2cpp_data\Metadata\global-metadata.dat`, et les métadonnées extraites dans `MelonLoader\Dependencies\Il2CppAssemblyGenerator\Cpp2IL\cpp2il_out`. Les outils Cpp2IL et Iced lisent ces fichiers hors ligne. Aucun appel au processus du jeu, aucune commande au personnage et aucune modification de la base active n’ont été effectués pour cette analyse.

Le client observé utilise Unity 6000.3.16f1. Les noms obfusqués ci-dessous sont ceux de ces fichiers, et ne doivent pas être extrapolés à une autre version. Il s’agit d’une preuve statique du chemin exécuté ; la validation visuelle des scénarios demeure un contrôle distinct.

## Remplacement des marqueurs par `iom`

Le handler natif `ehl.ecc(iom)` parcourt d’abord le dictionnaire `RoleplayEntitiesService.dnil` des entités PNJ présentes et appelle `RoleplayEntitiesService.yad(Entity)` pour chacune. `yad` annule le chargement de marqueur en attente via `eho.xye(actorId)`, puis retire les décorateurs de types 3, 5, 4 et 6 via `EntityDisplay.rji`.

Le handler parcourt ensuite les lignes de carte du message. Il appelle `RoleplayEntitiesService.yae(iok)` lorsque la carte courante existe et que son identifiant égale celui de la ligne. Le désassemblage x64 direct a été nécessaire ici : la représentation ISIL normalisait l’instruction `test` en `Compare`, ce qui rendait le branchement ambigu.

À l’adresse `0x1816C2C50`, le code compare les identifiants ; `sete cl` calcule leur égalité, puis `test al,cl` la combine avec la présence de la carte courante. Le saut à `0x1816C2C5B` évite l’appel si cette condition est fausse. L’appel à `yae` se trouve à `0x1816C2C70`.

`yae` parcourt les lignes PNJ et recherche chaque identifiant contextuel dans le dictionnaire des entités. Pour une entité trouvée, la sélection de quête passe par `lf.nyw`, puis `yaf(Entity, QuestData, bool)` applique le décorateur correspondant. `yaf` annule également les anciennes demandes de chargement pour cet acteur.

Les champs du schéma par défaut correspondent aux métadonnées installées :

| Message | Champ protobuf | Valeur | Offset natif |
| --- | --- | --- | --- |
| `iom` | 1 | liste des lignes `iok` | `0x20` |
| `iok` | 2 | liste des PNJ `ioi` | `0x20` |
| `iok` | 3 | identifiant de carte | `0x28` |
| `ioi` | 2 | quêtes proposées | `0x20` |
| `ioi` | 3 | quêtes à valider | `0x28` |
| `ioi` | 4 | identifiant contextuel du PNJ | `0x30` |

`QuestMessages.Marks` fournit précisément l’identifiant contextuel dans ce dernier champ. Une liste vide efface les anciens marqueurs ; l’absence d’un PNJ dans le remplacement retire son marqueur sans supprimer l’acteur. Le marqueur initial peut aussi provenir du bloc de quêtes inclus dans son message d’apparition.

## Réannonce d’un acteur existant

Le chemin `ehl.xxk(jsn)` → `ehl.xxl(ljx)` → `RoleplayEntitiesService.xzo` → `ekf.xzo` recherche d’abord l’entité existante par identifiant, via `feu.xsw(Int64)`. Lorsque celle-ci existe, il la met à jour via `xze` ; la branche de création est distincte. La méthode `wd.Add(Entity)` refuse également un identifiant déjà présent dans son `HashSet<Int64>`.

Cette preuve ne justifie donc pas d’ajouter un retrait systématique avant chaque réannonce. Elle ne remplace pas le test serveur des doubles émissions : deux annonces constituent toujours un comportement inutile, et deux placements possédant des identifiants différents peuvent produire deux acteurs. Le test d’eau compte les annonces par modèle de PNJ et contrôle aussi son identifiant contextuel.

## Régressions couvertes

`QuestNpcMarkerRefreshTests` contrôle les vrais événements `NpcsMapQuestStatusUpdateEvent` émis quand la quête 1998 démarre, atteint son PNJ de retour et se termine. Il contrôle aussi l’objectif libre 14115 de la quête 1977 sur les quatre emplacements d’investigateurs. Après validation de la réponse, le marqueur disparaît du remplacement, tandis que le PNJ reste présent. Un second joueur ne reçoit pas les mises à jour du premier.

`HolyWaterNpcAppearanceTests` passe par la véritable requête d’utilisation d’objet `ItemUseHandler.UseAsync` pour chacune des trois eaux de la quête 2008. Il contrôle l’absence du fantôme avant utilisation, une seule annonce après, la présence d’un seul placement, la consommation de l’eau, l’attribution de la suivante lorsque prévue, l’absence d’effet pour un second joueur et l’innocuité d’une requête répétée pour l’ancien identifiant d’objet.

## Fichiers de preuve hors ligne

Les fichiers sont regroupés sous `D:\DofusInfinite\Maintenance\QA` :

- `bugreport-marker-branch-native.txt` : désassemblage x64 du handler `iom`, branche de carte courante.
- `bugreport-marker-metadata.txt` : types protobuf, champs, offsets et getters du client installé.
- `bugreport-marker-handler-metadata.txt` : adresse et longueur du handler natif.
- `bugreport-npc-show-step4.txt` : recherche d’entité existante et branches de mise à jour/création.
- `bugreport-npc-show-step5.txt` : suppression et application des marqueurs (`yad`, `yae`, `yaf`).
- `bugreport-npc-show-step6.txt` : handler `iom`, dédoublonnage par identifiant dans `wd.Add`, mise à jour des acteurs existants.

Les commandes et résultats des tests consolidés sont conservés séparément dans les journaux QA. Aucun résultat de test automatisé ne doit être présenté comme une validation visuelle en jeu.
