# Ohwymi (Saharach): native quest validation

## Quest 1839: La cité des truites — 3/3 objectives

On 9 December 2026 the dedicated QA character accepted Laurence's quest at 13:01:29 CET. Four ordinary native victories in Gorge des Vents Hurlants yielded 6, 5, 6 and 3 entrails (20 total), with no quest-item grant. The conversation consumed all 20 at 13:04:58 and marked objective 12167. The scripted native fight against Zigg (4771) was won at 13:06:27 and marked 12168. Opening Laurence's dialogue again triggered the native talk objective 12169 and persisted the quest completion. Reward deltas measured after the battle and before/after the final conversation: 2,355,863 XP, 32,280 kamas, item 18564 x5.

The normal quest route and rewards already worked on the running primary server; no gameplay content correction was required for this quest. QA travel and elevated combat stats accelerated the test; ordinary-level difficulty and alternative dialogue branches were not validated. The automation's terminal-dialogue expectation was incorrect (the NPC correctly returned to its default dialogue after quest completion); the completion and rewards were separately checked in the persisted journal and inventory. Reference: https://www.dofuspourlesnoobs.com/la-cite-des-truites.html.

Area coverage: 21/36 (58%); project coverage: 868/1976 (43.9%).
