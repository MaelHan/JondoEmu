# Ohwymi (Saharach): native quest validation

## Quest 1839: La cité des truites — 3/3 objectives

On 9 December 2026 the dedicated QA character accepted Laurence's quest at 13:01:29 CET. Four ordinary native victories in Gorge des Vents Hurlants yielded 6, 5, 6 and 3 entrails (20 total), with no quest-item grant. The conversation consumed all 20 at 13:04:58 and marked objective 12167. The scripted native fight against Zigg (4771) was won at 13:06:27 and marked 12168. Opening Laurence's dialogue again triggered the native talk objective 12169 and persisted the quest completion. Reward deltas measured after the battle and before/after the final conversation: 2,355,863 XP, 32,280 kamas, item 18564 x5.

The normal quest route and rewards already worked on the running primary server; no gameplay content correction was required for this quest. QA travel and elevated combat stats accelerated the test; ordinary-level difficulty and alternative dialogue branches were not validated. The automation's terminal-dialogue expectation was incorrect (the NPC correctly returned to its default dialogue after quest completion); the completion and rewards were separately checked in the persisted journal and inventory. Reference: https://www.dofuspourlesnoobs.com/la-cite-des-truites.html.

Area coverage: 21/36 (58%); project coverage: 868/1976 (43.9%).

## Quest 1844: Le bout du tunnel - 6/6 objectives

Native 3.6.10.11 QA replay on 9 December 2026, 13:28:58-13:32:31 CET.
- Accepted from Nosya la Ronge (3724) on the Coast of the Pack.
- Won three solo encounters against Mulou enrage (4795) on maps 171967495, 171705867 and 171706379, respectively obtaining items 18641, 18642 and 18643 (each 0 -> 1 by the native drop tables, no item grants).
- Returned all three trophies in the native dialogue; inventory deltas were -1 each and objectives 12194-12196 were persisted.
- Entered the tunnel using reply 32213; objective 12197 and actual arrival on map 174852102 were observed.
- Defeated both scripted enemies (4797 and 4798); objective 12198 and shell 18644 (0 -> 1) were observed.
- Used return element 509744. Objective 12199 completed the quest, persisted the finished state and awarded 2,355,863 XP and 32,280 kamas at 13:30:02.
- Reopened Nosya's completed dialogue and used reply 32212 for a second round trip at 13:32:31; no second quest fight or reward was triggered.

Preserved Nosya's existing quest 1868 dialogue. Reconstructed unmeasured NPC/landing cells and the two-enemy encounter from native client data and the public walkthrough (https://www.dofuspourlesnoobs.com/le-bout-du-tunnel.html); exact official positioning and ordinary-level combat balance are not established. QA travel and elevated stats were used, not direct objective or reward grants. An unrelated ordinary monster group was accidentally engaged during the first post-completion replay attempt, won, then the passage test was retried successfully.

Targeted existing regression suite: 69 passed, 1 failed (pre-existing AuthoredDialoguesTests start-line mismatch on Nimaltopia quest 1847). No claim of a fully green suite.

Area coverage: 22/36 (61%); project coverage: 869/1976 (44.0%).
