# Sidimote quest restoration: validation report

Client version: 3.6.10.11. Local native-client walkthroughs, 6 December 2026.

The following results refer to the contributed quest content, not the upstream
repository's official completion totals.

| Quest | Native-client validation |
| --- | --- |
| 1871 - La bete interieure | Complete: acceptance, ten collected resources, transformations, encounter, payment and final report. |
| 1874 - Le trou du culte | Complete: six clues, four pages, native cave entrance, cultist victory, page drop, follower escort, final report and both rewards. |
| 1882 - Les goules a zero | Complete: acceptance, all four ten-kill counters, final report and both reward items. |
| 1872 - Allumer le feu | Partial: five of six bones obtained. Meulou dungeon and final tomb placements remain unverified in the native client. |
| 1858 - Le mort dort | Complete: all 11 objectives, ceremony victory, native tavern purchase, prison dialogues, mechanism and final report. Reward item 13491 increased by five. |
| 1859 - Faire le mort | Started: native acceptance, militant dialogue and receipt of formula 18837. Potion application and expiry validated in integration tests; remaining native objectives not yet complete. |

## Quest 1882: observed cumulative progress

Eight consecutive victories against native monster groups advanced the four
persisted counters as follows (capped at ten for each objective).

| Victory | 4878 | 4879 | 4880 | 4881 |
| --- | ---: | ---: | ---: | ---: |
| 1 | 1 | 2 | 1 | 2 |
| 2 | 4 | 2 | 4 | 4 |
| 3 | 5 | 3 | 4 | 7 |
| 4 | 5 | 5 | 6 | 10 |
| 5 | 7 | 9 | 6 | 10 |
| 6 | 8 | 9 | 8 | 10 |
| 7 | 9 | 9 | 9 | 10 |
| 8 | 10 | 10 | 10 | 10 |

The final native replies 33441 and 33440 completed the quest. Each of its
reward items (19072 and 19073) increased by exactly three. A subsequent
read-only journal check confirmed that the quest remained completed.
No quest flags or reward items were granted by the test harness.

## Regression coverage and limits

The 59 filtered server regressions passed after the cultist visibility
correction. During the native walkthrough, the first-arrival visibility
problem was reproduced and the quest was completed after exiting and
re-entering the cave. The revised condition was then deployed and tested
with the automated first-arrival regression. A fresh native walkthrough
of that first entrance is still desirable.

The bone-to-tomb mapping in 1872 is inferred; compare against an official
capture before declaring exact parity. The current results do not justify
changing the upstream README completion totals.

## Brakmar cemetery and prison: native validation

The ceremony encounter and all eleven objectives of quest 1858 were
completed through the real client. Beer 2044 was bought from the tavern
merchant for 20 kamas and consumed in the prison handover. The mechanism
interaction advanced objective 12365, and the final Karl Groucho reply
32870 completed the journal and awarded five of item 13491. Quest 1859
was then accepted; the militant replies 32880, 32879 and 32878 gave one
formula 18837 and completed objective 12367.

Native movement reproduced two disconnected cage landings, westbound
216663046/487 and eastbound 216530950/201. Saved visitor recovery returned
the character from cells 473 and 243 to the corresponding main walkways.
After deployment, both native crossings were observed in the server log:
216530950 -> 216663046 landed on 333 facing 4, and 216663046 -> 216530950
landed on 465 facing 0. These cells were inferred from connected client
geometry and confirmed locally; they are not official packet captures.
Recovery is scoped to the documented cells on the same map, and excludes
characters subject to an actual jail sentence. No quest flags or items
were granted by the QA harness.

The full server build with the first prison correction passed 7,811 tests
(6,582 general, 36 connection, 232 game and 961 server). The subsequent
eastbound data-only correction added eight regression cases; 17 targeted
tests passed, including the cemetery quests and exact arrival recovery.
Both corrections were deployed and tested on the primary local server.
