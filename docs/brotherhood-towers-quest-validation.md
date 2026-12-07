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
