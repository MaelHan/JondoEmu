# Cania quest validation

**Cania native validation (8 December 2026): 24/26 (92%).** Manitou quests 2484 and 494 replayed through real victories, item consumption and rewards. Fixed Bob the Enutrof selecting a finished predecessor over active quest 494. One new credit (494); 2484 was already recorded. Global coverage **743/1976 (37.6%)**. [Validation report](docs/cania-quest-validation.md).

## Native Manitou replay

- Quest 2484 accepted through Bob, genuine victory against monster 2802 in arena 166855170, native drop of item 10902 and consumption on reply 70392. Completed at 11:55:29, 3,323,249 XP and item 28276 x1. Already credited historically.
- Quest 494 accepted through Bob after 2484 via reply 7602. A second real victory yielded item 10902. On returning, Bob wrongly opened message 7599 (completed 2484) rather than 7601 (active 494), preventing hand-in. Reordered his existing opening rules so both active quests precede the finished predecessor. No general dialogue semantics changed. Primary dialogue content backed up and reloaded in 2338 ms. Native message 7601 then offered 70392, consumed item 10902, and completed objective 3532 at 11:56:57. Reward: 3,323,249 XP and item 28276 x1.
- Dedicated boosted QA character, QA travel to Bob; no quest items, objective completion or rewards injected. Client remained in background.
- The historical README had 23/26 while content lock had 24/26. Add only the newly verified, previously unlocked 494; leave the discrepancy for separate reconciliation, and do not claim area complete.

Regression gate: 7 CaniaManitouQuestContent and PlayedQuestContent tests passed, zero failed, including the active 494 with finished 2484.
