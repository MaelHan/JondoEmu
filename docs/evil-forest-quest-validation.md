# Evil Forest native-client validation — 2026-12-07

## Persistent journal and rewards

| Quest ID | Native objectives | Completion / rewards |
|---|---:|---|
| 2450 | 6/6 | Finished; journal timestamp 1796645213; +1,190 kamas, +63,566 XP |
| 2451 | 0/11 | Not accepted; requires objective 18502 of quest 2446, itself gated by the preceding quest chain |
| 2452 | 5/11 | Active; first Malter encounter won; remaining objectives 18587–18592 |
| 2453 | 8/11 | Active; remaining objectives 18562–18564 |
| Total | 19/39 | 1/4 individually completed |

Quest 2450: ordinary materials 14278, 746, 2268 handed over; waiting gate observed; pendulum 26670 received; final item use entered the maze (220987393), completed the quest and paid the recorded rewards.

Quest 2452: accepted after 2450; journal 18582–18586 persisted; victory against the first Malter group confirmed in-game and recorded at 13:18:52. Second encounter launched but abandoned after repeated client AFK auto-passes; no credit claimed.

Quest 2453: all six clues collected, four sectarians questioned, disguise 26766 obtained, native guard reply 68173 teleported the character into the Black Tree interior (221251588), then ritual dialogues completed 18561. Journal 18550, 18555–18561 persisted. The first ritual combat launched but was abandoned after recurring AFK auto-passes; final victory and reward remain unverified.

## Fix and verification

Commit `22340b2`: require the disguise and the actual interior map for objective 18560, rather than the exterior map 220988932. Regression reproduced premature completion on the exterior before the fix. Tests cover exterior/interior with and without the disguise and ordered Malter encounters (rejecting wrong monsters, order and defeats). Targeted suite: 18 passed, zero failed. The authored objectives content was backed up and reloaded on the primary server; the native journal confirms 18560 on map 221251588 at 13:26:08. No full repository test suite run for this change.

## Limitations and next checkpoints

- Tests use an isolated boosted QA character, material supplies and travel shortcuts; no quest completion flags or reward values were injected. Actual fights, dialogues and final rewards are required for completion.
- Client repeatedly sent automatic AFK turn finishes during native combats. Client reconnection restored one real victory but did not permanently solve the issue. Two unfinished fights were abandoned in the client without claiming victory.
- The dedicated QA client was restarted to recover its connection, then returned to background; physical input was not used. No unfinished test worker is left running.
- Preserve 2451 prerequisites (2446 and preceding quests, including 2442–2445 and their conditions); do not bypass them.
- The upstream 3/4 baseline does not identify its individual quest IDs. Preserve that estimate and the overall 732/1976 until the overlap can be resolved, rather than double-counting 2450 or partial runs.


## Follow-up: prerequisite chain and QA combat blocker (2026-12-07)

Native client journal and reward deltas:

| Quest | Objectives | Kamas | XP | Items / caveat |
|---|---:|---:|---:|---|
| 231 | 4/4 | 1905 | 95458 | Required resources consumed |
| 232 | 4/4 | 1905 | 95458 | Required resources consumed |
| 1958 | 3/3 | 151 | 6226 | 6898 x1 |
| 1959 | 6/6 | 303 | 12454 | 7113 x1; Nowa defeated |
| 2009 | 19/19 | 0 | 10319 | 18 already credited at acceptance; final dialogue verified |
| 1969 | 13/13 | 936 | 41277 | 13487, 13727, 13726, 13494 x1 each; both fights won |

439 accepted (only acceptance required at this point); 1960 accepted and objective 13898 completed, 1/18. The Council room was reached using the genuine staircase. NPC 4325 Fallanster was absent because the official spawn criterion depended on finishing 1962 or having 2192. Commit a95b1ec adds active 1960/1962 to the existing predicate, retaining the same location and subsequent criteria. Five new regression cases passed (including unrelated players excluded). The live reload was refused by the foreground safety guard; backed-up live JSON restored. Native confirmation remains pending.

Commit 98f1dc7 adds an opt-in, exact-account/character, loopback solo-PvM QA clock, off by default. The configured local QA character may receive 120 seconds per turn and server ignores the premature client AFK request; normal fights, PvP and group fights excluded. 26 targeted tests passed. First general suite run: five Dream-related failures, 6655/6660 passed. Separate Dream rerun: 42/42. Full publication retry: 6660 general + 36 connection + 232 game protocol + 961 server = 7889 passing, zero failures. The new executable is staged, not deployed or verified in the native client. Additional targeted rerun covering the clock and Fallanster: 14/14.

No claims of Forest quest 2452/2453 completion: still 5/11 and 8/11; 2451 not accepted. The zone inherited estimate stays 3/4 and global count 732/1976 until overlap is resolved. The QA client was foreground at the last check; no physical input, forced focus change or further native input was sent.
