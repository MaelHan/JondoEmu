# Brotherhood Towers: native-client validation

**Towers of the Brotherhood of the Forgotten (8 December 2026): native QA started.** Quest 1938 (La colère des dieux) is completed, 4/4 objectives, 656,249 XP received. The existing 17/18 (94%) legacy count is unchanged until its unidentified quest IDs are reconciled. The final goddess dialogue required leaving and re-entering the map; same-map conditional NPC refresh is still a defect to investigate. [Native validation report](docs/brotherhood-towers-quest-validation.md).

Quest 1938: Elya Wood replies 36151/36147, temple statue element 511686 (map 183763970) to map 188219392, objectives 13470, 13471 and 13472, then goddess Feca replies 36239/36238/36236 after re-entry. Completion persisted at 00:24:40 local time; observed XP delta 656249, kamas delta 0. No forced completion or reward injection. Dedicated boosted QA character and travel shortcuts used.

Before re-entry the final NPC could not be opened despite its prerequisite being recorded; after re-entry its normal dialogue appeared. This is a reproduction of the existing same-map refresh symptom, not yet a confirmed root cause or fix.


## Quest 1939: ingredient handover restoration

**Quest 1939 (L’arme fatale): ingredient handover restored and verified in the native client.** The Sadida priestess now consumes all eight required ingredients and grants the Necronyx doll; before the fix only the first ingredient objective completed. Four focused regression tests passed, including fresh and interrupted handovers. The quest remains in progress; the zone and global completion totals are unchanged.

The multi-objective reply 36252 previously used the first objective as its primary completion (13476), while the reply handler completes the other entries before the primary. The primary is now the final required objective 13483. The fix was deployed to the primary server through the supported content reload and tested against the actual partially completed journal: all eight ingredient objectives and doll objective 13484 completed, and the doll entered the inventory. The first two sacrifice items (19517 and 19518) were subsequently earned from native fights and consumed via the native inventory. Ordinary ingredients were supplied to the dedicated boosted QA character; sacrifice items and objectives were not injected. Final reward is not yet validated at this checkpoint.


## Quest 1939: complete native validation

**Quest 1939 (L’arme fatale) completed in the native client:** 18/18 objectives, all four sacrifice items earned in real fights and consumed through the inventory, final dialogue with Sadida, 5,249,999 XP and 87,960 kamas received. Two distinct Brotherhood quests (1938 and 1939) are now independently validated; the unidentified 17/18 legacy baseline prevents adding them a second time. Quest 1954 has been accepted. [Evidence](docs/brotherhood-towers-quest-validation.md).

Native progression: raw Necronyx (13473), Gobanos (13474), Sadida priestess (13475), all eight ingredient handovers (13476–13483), doll (13484), Armutins (19517), Goules (19518), Maudits (19520), Brûlâmes (19519) from five actual won fights (one Goule victory without the drop); each sacrifice was consumed by native inventory action (13485–13488). The priestess accepted the filled doll (13489), then the god Sadida completed 13491 at 00:56:24 local time. The persisted journal is finished and the balance deltas match the recorded reward. As for quest 1938, map re-entry was used for the conditional final NPC. No direct journal completion, sacrifice grant, forced victory or reward injection. Ordinary ingredients were provided to the isolated QA character; QA travel shortcuts were used.


## Quest 1940: native completion and baseline reconciliation (8 December 2026)

**Brotherhood Towers: quest 1940 completed; historical count reconciled.** La guerre des Marches: 19/19 objectives, native ambush and Arak’Imperitax victories, all four horns collected and spent, 2,624,999 XP and 43,980 kamas received. The upstream played-quest lock identifies the sole remaining ID as 1954 (Les cœurs livides). Three distinct quests have been replayed locally (1938, 1939, 1940); the total remains 17/18 (94%) and 733/1976. A quest-driven same-map NPC visibility correction passes 428 focused quest/content regressions; its native-client deployment and verification are still pending. [Evidence](docs/brotherhood-towers-quest-validation.md).

All 19 objectives were completed using the actual client, including book use, four signs, Uginak ambush (3098), eye use, stele and parchment, four distinct horns, offering (four horns consumed, tree blood received), well and tomb, victory against 5191, and final NPC dialogues. Server log at 01:13:26 confirms step 2580 paid 2,624,999 XP and 43,980 kamas; the raw QA event contains a bad XP baseline and a mislabeled resumed-fight event, so the server reward and fight creation records are authoritative. Parent objective 13591 was credited. No quest items or wins were injected; dedicated boosted character and QA travel shortcuts were used.

The upstream lock Jondo.Unity.Tests/Content/played_quest_rows.json at 23dbb40316668876865a18b097cd59cab556da2f lists 17 distinct IDs in category 42: 1938, 1939, 1940, 1942, 1943, 1944, 1945, 1946, 1947, 1948, 1949, 1950, 1951, 1952, 1953, 1955, 1956. Only 1954 is absent. Thus the already published count is not increased for replaying 1940.

## Conditional quest NPC refresh: source correction

Quest start and progress now take a session-local snapshot of quest-conditioned visible NPCs, coalesce nested changes, and send explicit show/remove events only for changed contextual actors to the affected session. Tests reproduce Feca appearing after objective 13472 and disappearing after completion, Sadida priestess appearing at quest start, no unchanged actor delta and no events for a peer. 11 focused tests and a 428-test quest/content regression run passed (zero failures/skips). This is a tested source change, not a claim that the running client has validated it. Primary deployment and an in-game replay remain pending.


## Quest 1955: native completion and duplicate ocean pearl fix

**Brotherhood quest 1955 (La quête sous l’eau) completed in the native client:** 6/6 objectives, ten ocean shards earned and delivered, water spirit defeated, Rimanda visited, final reward 5,249,999 XP, 87,960 kamas and item 19412 x1. Duplicate pearl loot fixed and deployed by content reload; seven focused tests passed. Four distinct Brotherhood quests have now been replayed locally. Quest 1954 remains pending, so totals stay 17/18 (94%) and 733/1976.

All ten shards were collected through native fights. One prolonged resurrecting-enemy encounter was abandoned through the native fight menu with no loot or victory recorded; the eight previously acquired shards were retained. Two subsequent solo-monster victories yielded the last two shards. The native spirit victory dropped two copies of 19563 because both the extracted monster table and legacy authored fallback rolled it. Reply 36534 took one, leaving the excess on the QA character. The fallback now uses the same possession and prerequisite criterion as the native table (including already rolled loot), avoiding double awards while retaining compatibility with older data. Three isolated actual fight-end-handler test cases cover the normal win, existing ownership, and missing shard delivery. Seven Brotherhood tests total passed. The primary content was reloaded successfully after a targeted backup and edit; no fresh native fight replay of the corrected drop is claimed because the quest is already completed. NPC Rimanda (3428) was visited on map 163054594; final reward persisted at 01:50:49. The background QA tracker was repaired locally to clear a dead actor tombstone when a resurrection event reuses its ID, and result panels now close by their own header. No forced wins, quest flags or quest loot injected.
