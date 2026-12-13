# PTS dialogue integration corrections — 2026-12-13

## Scope and evidence

The first full build of integration commit `995d3ed` reported 7,329 passing tests and five failures out of 7,334. The failures were the three `AuthoredDialoguesTests` guards described below, the Xelorium prerequisite reply guard, and the global passage registry guard invoked by `IncarnamPortalTests`.

The corrections change authored dialogue content and the scope of one Xelorium assertion. They do not disable a registry, native objective, reachability, or historical-content guard. No server or client was operated during this correction.

Native evidence was read from the isolated preflight copy of `bases/world.db`: `NpcTemplates.Data.dialogMessages` and `dialogReplies` identify the client's message/reply IDs and translation keys; `Translations` supplies their texts. `datos/quests_3.6.10.10.json` supplies each quest's declared first-step message. These sources establish the IDs, text, and declared acceptance line. They do **not** encode the full reply-to-message graph. Reconstructed edges are identified below and are not claimed to be newly captured gameplay.

## Missing destination messages

Five existing `next` edges pointed to messages missing from their effective trees. Each destination is present in the corresponding native NPC template and has a translated explanatory message. The messages were added with an empty choices list, as terminal information; the dialogue client can close such a line. The existing quest action and `next` edge are preserved.

| NPC | Effective map | Existing reply | Restored message | Purpose of the message |
| --- | ---: | ---: | ---: | --- |
| 1261 | 54174510 | 8583 | 8535 | The tracker dog follows the scent toward the grocery shop. |
| 1350 | 54170912 | 8622 | 8572 | The witness explains the shopkeepers' absence. |
| 1350 | 54175019 | 8621 | 8572 | The same witness account in the other map variant. |
| 1372 | 54171975 | 8667 | 8616 | Asselo gives the instructions for collecting the remedy ingredients. |
| 2047 | 112204547 | 17549 | 14964 | The Count's closing speech after the already-bound objective7466 reply. |

Adding a destination does not credit another objective or grant another item. In particular, reply17549 still owns the existing7466 event; the new terminal message does not duplicate it.

## Native quest offer and acknowledgment branches

### Quest596, NPC1374

The existing acceptance is reply8415 on message8365. Its native first step declares message8364, which gives the directions to the crates. The acceptance now continues to that restored terminal message. The reply's start action and original eligibility criterion are unchanged.

### Quest1331, NPC1999 on map108922368

The previous branch started the quest on reply17343, a general question about the NPC's work, on message14809. The native first step instead declares message14848. Native texts identify message14810 as the description of the NPC's job, reply17404 as the follow-up question, message14848 as the explanation mentioning the wanted notices in the tower, and reply17403 as the decision to visit the tower.

The corrected authored sequence is:

1. Existing message14809 / reply17343 continues to14810, without prematurely starting1331.
2. Reply17404 continues from14810 to restored message14848.
3. Reply17403 on14848 starts1331.

The full original eligibility criterion remains on the offer and on the acceptance: `PL>179&Qf=626&Sc=703&Qa!1331&Qf!1331`. The1334 branch through reply17347 is unchanged.

**Evidence limit:** acceptance on14848 is required by the native quest catalogue. The two connecting edges are reconstructed from the native dialogue text and the existing conversation context; they have not been captured or replayed in a native client in this integration session.

### Quest1327, NPC2028 on map109577731

The authored offer used messages14795–14797, while the native first step declares14792. The following pairs have **exactly identical translated text** in the native database:

| Existing message/reply | Declared-branch counterpart |
| ---: | ---: |
| Message14795 | Message14792 |
| Message14796 | Message14793 |
| Message14797 | Message14794 |
| Reply17326 | Reply17322 |
| Reply17327 | Reply17323 |
| Reply17325 | Reply17321 |

The offer reply17328 now enters14792. The equivalent chain14792 /17322 →14793 /17323 →14794 /17321 preserves the existing sequencing, eligibility criterion, and acceptance behavior using the native declared branch. The old14795–14797 fragments and their choice locators remain present.

**Evidence limit:** the message/reply identity and text equivalence are native data. The connections reuse the authored ordering of the equivalent branch; no new native gameplay verification is asserted.

## Effective map variants

### Abrazelon, NPC4326 on map188744199

`NpcDialogueContent.For` selects the exact `(npc, map)` tree before falling back to `(npc, 0)`. It does not combine the two. Frigost's map-specific tree therefore masked the summon-mastery additions that were present only in the generic tree.

The already-authored mastery delta is now also present in the effective map-specific tree:

- Message30864 receives the guarded passage reply77786 and the guarded introductory reply77780.
- Messages30873 and30865 receive that same guarded introductory reply77780.
- Messages57170,57171,57172 are copied from the existing generic tree, including the final reply77781 / passage77781.

This is a copy of an existing implementation, including its criteria `PT!18646&PO=24053` and `PT!18646&PO!29512`. Frigost's quest632 / reply37275 / objective4095 is unchanged. The passage registry guard remains active.

### Xelorium prerequisite guard

NPC1590 has two mutually exclusive dialogue variants, generic map0 and map91753989. Each has one reply22951 for objective9145 and gift15871. Aggregating both variants before `Assert.Single` incorrectly treated them as simultaneously active choices.

The test now checks the exact variants `(1590,0)`, `(1590,91753989)`, and `(2339,130023939)` independently. Every variant must still have exactly one matching reply, quest1592, the expected completion, the expected gift, and the matching `beforeObjective` gate. No Xelorium dialogue or reward has been removed or duplicated to satisfy the assertion.

## Duplicate exit reply

NPC2635 / message19070 contained a bare reply22729 before the existing reply22729 that teleports to140641537. The earlier ungated duplicate masked the working exit. Only that empty duplicate was removed. The original teleporting reply and all quest1568 and1906 actions remain present.

## Historical content and validation limits

All 3,991 dialogue trees remain present. A comparison of stable `(npc, map, line, reply)` locators against995d3ed found **no removed locator**, including the remaining real22729 exit. No historical played-content row or native-play history was removed or regenerated. These changes therefore require no additional locator migration beyond the separately documented 34 binding-kind migrations.

The historical replay records retain their original meaning. These repairs are supported by native catalogue/text inspection and server tests; neither proves that every imported quest chain has now been replayed in game.

## Verification

The following combined focused run passed **41/41**, with zero failures or skipped tests:

- `AuthoredDialoguesTests`
- `XeloriumQuestContentTests`
- `PlayedQuestContentTests`
- `IncarnamPortalTests`

The run used the isolated preflight database with `JONDO_EMULATOR_ROOT` set to the preflight source and `JONDO_CONTENT_ROOT` set to the corrected working content. Only the test assembly was rebuilt; existing dependency artifacts were reused with `BuildProjectReferences=false`.

Evidence:

- `D:\DofusInfinite\Maintenance\PTS-build\20261213-frigost-preflight-r1\logs\dialogue-guard-fixes.log`
- `D:\DofusInfinite\Maintenance\PTS-build\20261213-frigost-preflight-r1\logs\dialogue-guard-fixes\dialogue-guard-fixes.trx`

Static checks found no missing `next`, `refused`, or `otherwise` destination and no removed historical choice locator. `git diff --check` passed.

The exact 173-test preflight selection also passed **173/173**, with no failures or skipped tests, using the corrected content and without rebuilding. Evidence is in `logs/pts-preflight-dialogue-fixes.log` and `logs/dialogue-guard-fixes/pts-preflight-dialogue-fixes.trx` under the same isolated preflight directory. The next full builder run must still validate the corrected committed snapshot through its normal gate.
