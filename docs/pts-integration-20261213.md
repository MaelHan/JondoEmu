# PTS integration through Frigost ? 13 December 2026

## Scope and provenance

This candidate updates the existing PTS source `d0af4b6b7b034d900e395975a5bf12661489956a` (deployed as `pts-20261212-pwak-d0af4b6b7b03`) while retaining its authenticated gateway, TLS transport, operator configuration and staff presentation.

The upstream baseline is JondoEmu v1.0.69, `fd40ae75cba1a1b20ad26eae63470d52ef2d70af`. The 42 merged MaelHan pull requests in the deployment inventory are ancestors of this integration. The three additional published PR heads are applied explicitly:

| Contribution | Published source |
|---|---|
| Pandala Island | Keka-Bron/JondoEmu#322, `5b15f6f41d327da79843aa1c2829e62957890452` |
| Frigost Island | Keka-Bron/JondoEmu#347, `00b8a8a99852297b143a2ee4ab990b471fd33182` and `2b71717037e781ff89a7f5532650e170b457bdf9` |
| Weapon damage and previews | Keka-Bron/JondoEmu#346, `52fd204d5a8074b188cff4d97aa27d2fe8c42063`, `a553161a9928efb5f8245329187f4808d41c86d0`, `1b910e5992604d1b1237193e7b455e73bff328cc` |
| Class-temple passages | `2856f1f58888c880c7ff03c7c4fddef130d34aa1` |
| Summon-mastery trial | `cb87d5e493274c64f6a3e17c808dea9a39349231` |
| Remaining challenge corrections and Klaus rematch | Relevant functional changes from `25cea12837f342183cd639851c70180e379109e8` |

The older bug-report changes for Soki, Grunobhat and Dreams are already supplied by the current upstream implementation. Their obsolete implementations and tests are not reintroduced. The existing final-challenge multicast verdict remains intact.

## Integration corrections

The Pandala and Frigost PRs were still drafts with failing integration tests when inventoried. This candidate normalizes redundant native quest bindings without removing the catalogue consistency guard. Explicit replies preserve their actor, native item quantity and prerequisite. Native events use ordering metadata where an additional completion handler is unnecessary. Item handovers have one owner, avoiding duplicate withdrawal by both a dialogue and a binding.

Specific corrections preserve the clock exchange for objective 7464, Willy's information before rescuing Maya, and the shared NPC dialogue on its two maps. The Idrissa rescue encounter is aligned with the current catalogue's three Kanimate abductors in one fight. Pandala objective 16861 uses its catalogue map, and celestial-arrival bindings require either an explicit map or at least one explicit subarea. Wukirigi targets opponents relative to its own team.

`pts-binding-migrations-20261213.json` records the 34 regression-locator changes from an event kind to `order`. Only the locator's representation changes: quest/objective identifiers and all other locator fields are retained, and no historical quest or content row is removed. The historical native-play records remain historical; these migrations do not claim that the full quest routes were replayed in a graphical client during this PTS update. Inventory, prerequisite and repeat-event behavior are covered separately by integration tests.

## Preservation and release gates

The public/gateway bootstrap does not create a demonstration account or promote an existing login. Staff identity comes from the authenticated account. The Lion/Eagle presentation and administrator-only Eagle restriction are preserved. The last weapon change in DatabaseManager does not alter account roles.

The release is built from one immutable Git export. The established builder reconstructs a separate test database from the committed world archive, compiles all distributed client/server modules, runs the general, protocol, server and module suites, and verifies the package manifest. Neither development databases nor operator configuration belong in the release archive.

Deployment uses the existing PTS transaction: maintenance, clean stop, database/configuration snapshot, release switch, restart and health verification. The persistent directories remain shared. The operator verifies the running executable and content hashes, preserved account roles and normal-player protocol entry before reopening public access. The Windows kit must match the same source and module manifest.

A protocol smoke establishes authentication, rights, map-entry messages and ordinary-account refusal of administrative commands. It does not establish graphical rendering or a new end-to-end play-through of every quest. Existing native clients and local development servers are kept independent of the PTS deployment.
