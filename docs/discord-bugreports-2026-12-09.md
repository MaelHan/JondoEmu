# Discord bug reports — 9 December 2026

## Delivery state

This change set is prepared in an isolated source worktree based on `e995785`,
with five targeted upstream commits through `e5db25f` integrated before the
remaining local corrections. The source branch is
`fixes/discord-bugreports-integrated-20261209`.
The primary server, its database and the native client have not been changed by
this work. Another validation session owns that client; the owner explicitly
requested that it finish before these reports are tested in the game.

**Native acceptance of the new changes is pending.** Automated regressions and
client-asset inspection are reported separately below. No quest coverage counter
is advanced by this change set.

## Report ledger

| Report | Finding and prepared change | Acceptance still required |
| --- | --- | --- |
| Le repos est dans le champ: spirits visible before holy water | Upstream e5db25f retains one water-gated placement on the official cells (Guy 272, Klaus 314). Upstream 4634138 suppresses the second explicit appearance after the quest tick already showed the spirit. | Enter each map before and after consuming its actual quest water; count visible actors. |
| Multiple/future quest objectives: Artempeth example | Upstream 9c17ecb supplies 17 explicit ordering bindings. Our nine overlapping bindings were removed. The four ingredients remain visible together, and crafting stays blocked until all four have been handed over. | Play the route and inspect the native journal after each transition. Other unspecified duplicate-step examples remain unconfirmed. |
| Clean Hands fails on damage | Judge direct damage only when the target is dead after the hit. Direct weakening no longer fails the challenge; a direct finishing hit still does. | Observe an offered challenge in a native fight, including both allowed and failing outcomes. |
| Tel est pris qui croyait prendre: Alberta | Upstream 87dc6be supplies the rumour choices in Alberta’s alternate openings and Sel Dawa’s post-class-quest opening. Overlapping local entries were removed; all three Alberta phases and Sel Dawa have focused coverage. | Play the natural prerequisites and the currently applicable opening through the final reward. Other class phases have automated coverage. |
| Completed quest markers remain on map/minimap | The current native client already removes tracked-objective markers on the matching completion event. No missing packet or reproducible bad event order was demonstrated. | Pin an actual tracked objective, finish the quest, inspect both maps; distinguish tracked objectives from manually placed destination flags. |
| Invisible hat v2 | The report icon matches item 26336, Director Grunob hat. Its mapped skin 4455 was deliberately withheld by the review list. Client icon and five skin orientations match; approve only this entry. | Equip on male/female Steamers in the client and restore prior equipment. |
| Missing question mark over NPC | Upstream 87dc6be recognises free-text objectives completed by NPC replies. Native-code inspection confirms the existing map-mark replacement event already refreshes displayed NPC markers. The proposed extra actor refresh was removed; tests exercise the actual replacement event and owner context. | Observe !/? transitions on the same loaded map and after completion. |
| Bûcherons en détresse: Artand | The older dice correction was already present. New upstream e902735 also limits the Bear-Man to one summoned bear and prioritises Artand’s invulnerability-removing throw when it becomes available again. | Native fight: observe Artand remove the Bear-Man protection and complete the encounter/reward. |
| Lande Sidimote cart | Current assets establish two underground endpoints and cart-adjacent interactive elements. The legacy NPC catalogue does not establish the current Unity interaction or actor placement. No invented spawn or route is added. | Reproduce on the current client and establish whether the cart itself or Marquis is the intended interaction. |
| Chacha Blues: Soki missing / no checkpoint | Closing the feeding conversation before its final choice hid Soki without granting his follower. Keep him reachable without follower 6768 and provide the normal walk choice again; prevent duplicate grants. | Interrupt and recover the dialogue, observe the follower, walk all four checkpoints, fight the mice and receive the final reward. |
| Ça sent le gaz: Rathrosk already free | Upstream cage/squirrel and pickaxe corrections are already present. A prior local native log records freeing Rathrosk and finishing quest 1960 with XP/kamas. | Fresh replay is not claimed for this session. |
| Companion relic does not grant emblem | Existing upstream relic correction is present; its automated regression passes. | Use an actual earned relic and observe the emblem/inventory transaction in the client. |
| Paul's quest bug hunting: Tournée d'inspection guard | Existing upstream dialogue-to-fight correction is present for both guards. | Open the actual guard dialogue and complete both fights; the other replies in the forum thread have not all been read. |
| Incarnam spyglasses | Typed document-selection fix is already present, with mapping/open-document tests. | Select actual viewpoints and verify the corresponding native document displays and closes. |
| Le repos: cannot retry Klaus after defeat | Preserve the first-conversation completion and expose a separate retry choice until the win objective is complete. Already consumed holy water is not required again. | Lose or abandon the first real encounter, return with no water, retry, win and finish the quest. |
| Scène de ménage: Kerubim feather handover | The handover requires five completed collection objectives and quest items 13651/13652/13653, one each. Ordinary Piou feathers do not satisfy it. See the secondary offline audit. | Verify the actual quest step, required feathers and dialogue eligibility; do not treat the tag as proof. |
| Original invisible hat | Earlier upstream mappings for the reported family are present. | Native replay remains distinct from v2 item 26336. |
| Missing resource list | Common resource-objective reveal handling and its regressions already exist. Artempeth's new ordering explicitly preserves parallel resource visibility. | Inspect the full list and handover in the relevant quest journal. |
| Steamer turrets count as allies for challenges | Exclude summons from Untouchable damage and Survivor death checks. Distribution credits kills to the summon owner and does not require each summon to kill independently. Existing turn/cast exclusions are retained. | Native Steamer fights with an actual offered relevant challenge. |
| Survivor offered solo | Normal offers now apply the actual non-summoned participant counts. Evaluate activation expressions with their OR branches, rather than AND-ing every fighter-count term. | Confirm solo offers and a qualifying group fight in the client. |

## Why the fixes are scoped this way

### Quest data and interrupted interactions

`official.json` is loaded after the authored spawn layer, so fixing only
`spawns.json` would leave the duplicate spirits visible. The regression loads
both layers and requires exactly one matching spirit on the official cell,
with the correct water and completion conditions. The two appearance fixes
come from upstream e5db25f and 4634138; the retry-after-defeat choice is additional.

Alberta has several opening messages depending on the class quest history.
Adding a choice to one opening cannot repair the others. All three openings are
covered, and normal objective revelation still controls whether the rumour is
offered.

Soki's meal and the follower grant are separate dialogue actions. Recovery must
work between them without charging another meal. The server regression checks
that the temple does not advance without Soki, then checks the actual compound
follower effect, its look, the first checkpoint and repeated map-entry behavior.
Its fixture explicitly initializes effect-field metadata as production startup
does; it does not depend on another test having initialized that singleton.

Artempeth uses the 17 upstream content dependencies. None replaces an existing
functional click/use/beat binding. Its native CraftItem objective still reaches
the crafting handler. Ingredient objectives remain parallel; completing the
last listed ingredient first does not reveal crafting ahead of the others.

### Challenges and appearance

Clean Hands uses the post-damage life state already available to the watcher.
The allowed indirect and summoned finishing-blow paths remain intact. Summoned
fighter exclusions are applied to concrete challenge checks, while the master's
kill attribution is retained for Distribution.

Normal challenge draws, automatic completion of the draw and the “any available”
check all use the same participant-aware selection. Activation criteria retain
OR alternatives for different party sizes.

The hat change does not approve other uncertain catalogue mappings. Only item
26336 leaves the review list. The evidence is matching installed client artwork,
not an official-server network capture and not a completed native equipment test.

### Actor markers and map flags are separate

NPC !/? markers travel in initial actor information and in the dedicated map-mark
replacement event (`iom`). Inspection of the installed native client confirms that
the latter clears old markers, checks the current map ID, then reapplies offers
and validation markers by contextual actor ID. The existing server already sends
this event on quest transitions. Upstream 87dc6be fixes the missing free-text
objective associations. An initially proposed additional actor refresh was
withdrawn after this evidence; no redundant actor recreation is added.

A repeated actor show also reuses the native entity by ID. Nevertheless, the
upstream quest-triggered appearance guard remains useful: it avoids sending the
same new spirit twice. The new water-use integration tests count actual packets
through the item-use handler, rather than only testing that guard predicate.

Map/minimap flags follow a different native lifecycle. Completion dispatches to
the quest tracker, which reconstructs objective marker keys and emits removals;
the cartography manager removes matching flags and redraws. Missing world-map or
subarea context can skip a key, but no server-triggered occurrence was proved.
No speculative extra packet or historical client-method patch is added.

## Upstream integration

Only the five report-related commits below were imported into the existing local
base. Their dependencies were checked in that base; this is not a blanket merge
of all upstream history. Original authorship is retained on those commits.

- [87dc6be — rumours and free-text NPC markers](https://github.com/Keka-Bron/JondoEmu/commit/87dc6be32d23efb307b99eab120c4927456f547f)
- [9c17ecb — Artempeth ordering](https://github.com/Keka-Bron/JondoEmu/commit/9c17ecb15eaa7737ff8cc2dd14403d31a38075c2)
- [4634138 — one quest-triggered NPC appearance](https://github.com/Keka-Bron/JondoEmu/commit/4634138ae81f96a54fcb59f46c587b2cd995229c)
- [e902735 — Artand repeated throws and bear cap](https://github.com/Keka-Bron/JondoEmu/commit/e902735af866ecb2699df5c38764254058586549)
- [e5db25f — water-gated spirits on official cells](https://github.com/Keka-Bron/JondoEmu/commit/e5db25fbdbb60bfb03275968caa64301c666ae54)

The public contribution is to start on e5db25f and carry only the complementary
changes, without the local QA/staff history or unrelated restored content.

## Verification

- Initial focused run: 137 passed.
- Expanded focused run: 159 passed.
- Combined diagnostic run after explicit Soki fixture initialization: 326 passed,
  including Dream/WaveArrival, combat, hat, Astrub content and marker regressions.
- First mandatory publish gate: 7,103 passed and 13 Dream-related failures.
  The publish correctly stopped. A late interactive-table publication was then
  reproduced poisoning the Dream map cache. The startup cache fix passed the
  controlled publication reproduction and the 327-test diagnostic subset.
- Repeat mandatory publish gate: 7,117 general, 36 connection protocol,
  232 game protocol and 978 server tests passed (8,363 total; zero failures or
  skips). A preparation build was published outside the primary runtime.
  This run preceded integration of the five newer upstream report fixes; the
  combined revision is covered by the final gate below.
- Post-integration focused run: 357 general tests plus 6 NPC-marker protocol
  contracts passed (363 total; zero failures or skips), including all three
  actual water-use flows and six map-marker transitions.
- Final integrated mandatory publish gate: 7,129 general, 36 connection protocol,
  232 game protocol and 978 server tests passed: **8,375 total, zero failures
  and zero skips**. The Windows preparation build completed with exit code 0.
  Runtime source: `d74bd32f138cbba8af2948efbeb65d181c8d2f64`; all data remained
  in the isolated worktree. No active server deployment was performed.
- Independent contribution checkout, based exactly on upstream `e5db25f`: Release
  build and **348 targeted tests passed**, with zero failures. Its code commit
  `25cea12837f342183cd639851c70180e379109e8` has the same stable patch ID as the
  local complementary commit. Local QA/staff history is not part of that branch.
- New native scripts were parsed and checked against the installed catalogue.
  They have not been executed. They require explicit client release, check the
  dedicated background process/account before input, use read-only DB snapshots,
  and obtain quest state, followers, combat loot and rewards through gameplay.

The native quest routes have a stop before the final reward so an actual quest
objective can be pinned through the UI and its marker cleanup observed. Combat
scripts do not use the global next-challenge override on the shared server.

## Gameplay references

These are the guides linked by the reports. Their older publication dates mean
that installed client data and observed current behavior remain necessary checks.

- [Le repos est dans le champ](https://www.dofuspourlesnoobs.com/le-repos-est-dans-le-champ.html)
- [Qui sème le vent récolte l'Artempeth](https://www.dofuspourlesnoobs.com/qui-seme-le-vent-recolte-l-artempeth.html)
- [Chacha Blues](https://www.dofuspourlesnoobs.com/chacha-blues.html)
- [Tel est pris qui croyait prendre](https://www.dofuspourlesnoobs.com/tel-est-pris-qui-croyait-prendre.html)
