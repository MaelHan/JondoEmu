# Kingdom of Amakna — restoration draft, 2026-12-08

Baseline: JondoEmu v1.0.61, public merge 95462b9. Kingdom of Amakna remains 36/38 and overall coverage remains 847/1976.

This branch is NOT production-ready and does not award a quest completion credit. No changes were deployed to the primary server for this draft. The quest entry chain, first three field maps and both protection wave encounter definitions are authored from client data; reply edges and spawn cells are inferred and must be checked in the native client.

## Quest 2487 — Cultures et turpitudes

Prerequisites: 2486 and 2408, level >179; the Grobe leg also requires 2176 and the Pandala pact quest. Confirm the latter's exact quest ID before implementation.

- 18930–18936: draft implemented. Emmy 2014, temple master 43, Simple 7159 on maps 88083730, 88085777 and 88081673. First fight template 7391 x3/3/4/4, second 7393 x4/4, protected ally template 7392. Wave timing and the ally's round-12 scripted behavior remain to be verified, along with exact dialogue order, native spawn location and quest gating. The final orchard blessing is non-combat.
- 18937–18938: Gobergine's payment / alternative item and follow-up with Simple, then the Grobe gardener (5895). Need exact native Gobergine template, shop/payment/item behavior, map and spawn.
- 18987: inspect the gardening hut on map 206831621; identify native element and condition.
- 18939–18944: six quest resources (28437–28442), twenty each. NPC templates 7153–7158, five locations per region. Must implement per-character 20-minute respawn, direct random 1–2 resources or solo defender encounter (template 7395) with 2–4 resources, optional pact hints, and Grobe's ghost-seeing alteration requirement. Do not substitute unrestricted gathering or auto-complete.
- 18945: hand over resources, correct answers, five-minute retry penalty, obtain actual compost item; verify item template.
- 18946–18949: return to the first field; use compost, reveal spirit 7160, correct formula, then garden gnome 7161 fight (monster 7397 and controllable Simple 7396).
- 18950–18952: Silvosse 2854, judgement scene, return to temple master; verify final 7015 reward from catalogue and inventory/currency/XP and journal persistence.

## Quest 2488 — Qui nous protège du Protecteur ?

Prerequisites 2487 and 2423.
- 18953–18955: NPC 37 (183763982), protector book and Maimane 6354 (183763978).
- 18956–18966: sigil acquisition in eleven native maps, including the individual protectors' mechanics.
- 18967–18968: reforge Menologium, blessing of the seasons.
- 18969–18971: Elya Wood, healing Dofus, cauldron.
- 18972–18976: Maimane, astral combat against Silvosse, recovery, Simple's choice and final report. Verify reward 7014. All 24 objectives require native completion.

Reference walkthrough: https://www.dofuspourlesnoobs.com/cultures-et-turpitudes.html . Dialogue/monster/map/quest IDs are taken from the local game catalogue and read-only world template database. No copied guide text or assets included.

## Regression evidence

925 selected existing Content/Quests regression tests passed, zero failed, on the draft. These tests are not proof that the newly authored objectives have been completed in a native client. Dedicated quest-level regression tests and an end-to-end native walkthrough are still required. Do not change README coverage or played-quest locks until the actual quest has finished and rewards have been observed.
