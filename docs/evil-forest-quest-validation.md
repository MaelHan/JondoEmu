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
