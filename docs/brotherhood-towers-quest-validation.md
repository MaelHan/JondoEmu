# Brotherhood Towers: native-client validation

**Towers of the Brotherhood of the Forgotten (8 December 2026): native QA started.** Quest 1938 (La colère des dieux) is completed, 4/4 objectives, 656,249 XP received. The existing 17/18 (94%) legacy count is unchanged until its unidentified quest IDs are reconciled. The final goddess dialogue required leaving and re-entering the map; same-map conditional NPC refresh is still a defect to investigate. [Native validation report](docs/brotherhood-towers-quest-validation.md).

Quest 1938: Elya Wood replies 36151/36147, temple statue element 511686 (map 183763970) to map 188219392, objectives 13470, 13471 and 13472, then goddess Feca replies 36239/36238/36236 after re-entry. Completion persisted at 00:24:40 local time; observed XP delta 656249, kamas delta 0. No forced completion or reward injection. Dedicated boosted QA character and travel shortcuts used.

Before re-entry the final NPC could not be opened despite its prerequisite being recorded; after re-entry its normal dialogue appeared. This is a reproduction of the existing same-map refresh symptom, not yet a confirmed root cause or fix.
