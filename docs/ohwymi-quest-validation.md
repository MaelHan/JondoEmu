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

## Quest 1827: Un probleme de serre-ure - 8/8 objectives

Native QA event timestamps (CET): 2026-12-09T18:40:44 to 2026-12-09T19:01:34. Acceptance and all objectives are recorded; the primary server journal persists completion. Final reward deltas: 2624999 XP and 43980 kamas. Additional reward: item 18538 x5.

Four successive native searches locate the key while the detector is held. Grogor acknowledges it, the greenhouse door opens, and the plant triggers one red and two blue guardians. The native victory drops the flower. The final dialogue completes the quest and awards the five-item reward; reopening the dialogue and both greenhouse passages gives no duplicate reward. The greenhouse-entry binding now declares prop 509645 so the normal quest redraw exposes the plant after objective 12160; the fight still requires Qo>12160.

The dedicated QA character used the native primary client in the background, admin travel and elevated combat stats. No direct objective or final reward grants were used. Exact official actor/arrival cells, ordinary-level balance and all alternate replies are not established. Reconstruction uses the local client catalogue and https://www.dofuspourlesnoobs.com/un-probleme-de-serre-ure.html.

Area coverage: 23/36 (64%); project coverage: 870/1976 (44.0%).

## Quest 1802: L'Etoile de la Mer - 8/8 objectives

Native QA event timestamps (CET): 2026-12-09T19:13:26 to 2026-12-09T19:26:03. Acceptance and all objectives are recorded; the primary server journal persists completion. Final reward deltas: 3971945 XP and 38960 kamas. Additional reward: item 18358 x3.

The native route includes Deks giving the decryption key, the recording and its replay, Ovee, ordinary dungeon entry and all five El Piko rooms, Airen rescued in the actual post-boss room, his return to the wreck, all six wrong blackbox answers rejected and retryable, the correct three-answer sequence and the final reward. The existing default NPC conversations remain available. El Piko guardian 3657 now exposes native key reply 31381 before keyring reply 31384; normal dungeon key checks and consumption remain in the existing door handler. An ordinary dungeon key (18422) was supplied to the QA character before entry; quest items were obtained through their native actions. Replaying the completed wreck conversation gives no duplicate quest reward. Native error texts are preserved; an unverified numerical electric-shock damage amount is not invented.

The dedicated QA character used the native primary client in the background, admin travel and elevated combat stats. No direct objective or final reward grants were used. Exact official actor/arrival cells, ordinary-level balance and all alternate replies are not established. Reconstruction uses the local client catalogue and https://www.dofuspourlesnoobs.com/l-etoile-de-la-mer.html.

Area coverage: 24/36 (67%); project coverage: 871/1976 (44.1%).

## Quest 1828: L'archeologie, c'est facile - 9/9 objectives

Native QA event timestamps (CET): 2026-12-09T19:49:54 to 2026-12-09T19:53:44. Acceptance and all objectives are recorded; the primary server journal persists completion. Final reward deltas: 5249999 XP and 87960 kamas. Additional reward: item 18537 x5.

The native route includes the dynamite search, Desmond and the detonator, Luc and the device handover, the explosion, the first ruin encounter, ten bandages obtained in ordinary native Bandleth fights and consumed in their handover, the second gated ruin and its encounter, then the final dialogue. The initial crate issue was a QA pointer offset: clicking the visible crate at (1046,395) in the 1280-pixel reference image naturally awarded dynamite18520 and objective12054 without a content change. The Desmond spawn is gated by Qa=1828|Qf=1828 so the official whole-map capture merge retains this quest actor. Luc at the starting map remains present until objective12057 is completed, allowing his post-handover question26469 to close normally. Previously, the objective12056 boundary sent ActorRemoved before that following question and left the native dialogue interface in an invalid state. Both guarded rooms were won in the native client. A repeated final dialogue and passages produced no duplicate reward.

The dedicated QA character used the native primary client in the background, admin travel and elevated combat stats. No direct objective or final reward grants were used. Exact official actor/arrival cells, ordinary-level balance and all alternate replies are not established. Reconstruction uses the local client catalogue and https://www.dofuspourlesnoobs.com/l-archeologie-c-est-facile.html.

Area coverage: 25/36 (69%); project coverage: 872/1976 (44.1%).

## Quest 1814: corrected investigation and native replay

Native QA (CET): 2026-12-09T19:46:56 to 2026-12-09T20:08:53. All 13 objectives were replayed from the latest native acceptance, with persisted completion. Measured reward: 297485 XP, 3990 kamas and 3 x item 18368. Repeating the completed dialogue produced no additional gain.

Investigation objective 11862 now requires talking to Ouroboulos Intrigant (NPC 3610) on map 173277698 and choosing native reply 30331 after the four testimonies, replacing the erroneous inspection of zaap 540297. Its actor and dialogue are restored. The trail, bag, Osmane fight with monsters 4692 and 4620, prison and final return were played. Four Bashar replies for quests 1814 and 1816 now accept the native prerequisite: objective 11754 of quest 1804 completed while that quest is active, or quest 1804 completed.

The QA route included a prison re-entry to refresh its NPC snapshot after Osmane appeared through an incremental actor packet. The existing prison spawn was correct; this was a QA reader issue and required no further game-content change.

Quest 1814 was already counted. Its obsolete binding lock is replaced and two actor/dialogue locks are added; the other 32 existing locks and both coverage counters remain unchanged. The dedicated native client ran in the background with admin travel and elevated combat stats. No objective or final reward was granted directly. Ordinary-level balance is not established.

## Quest 1815: Le quiki de tous les quikis - 18/18 objectives

Native QA event timestamps (CET): 2026-12-09T20:39:19 to 2026-12-09T20:51:25. Acceptance and all objectives are recorded; the primary server journal persists completion. Final reward deltas: 1985972 XP and 19480 kamas. Additional reward: item 18363 x5.

The native route includes the letter handed to Ammar, the trash bag received from Pikmama, the spice-consumer victory, disposal of the bag, Anne and the investigation, Tolerro and Meteur, both native mine passages, the abomination encounter and the final dialogues. Native combat packets independently confirm eight enemies (contextual IDs -8 through -15) and seven NPC allies (IDs -1 through -7) on battle map 173672966 between 20:40:18 and 20:41:20 CET. Monster template identities are taken from the reviewed encounter configuration. The native client recorded victory. The QA attack helper avoids targeting allies. The letter and bag are consumed once, and the completed dialogue gives no duplicate reward. Existing global conversations are preserved. Anne (NPC 3582) on map 173539843 now uses the official criterion Qa=1815&Qo>11875, matching her appearance after the second rubbish interaction; only this criterion field is changed in the official capture. Dagmar (NPC 3578) in the mine is moved from reconstructed cell 436, hidden by foreground scenery, to free walkable cell 341 without changing her criterion. After reload and a native mine re-entry, her name hover and replies 30438/30437 completed the final reward. Four prerequisite choices at NPC3557 now follow the native1804-after11754-or-completed criterion for1814/1816. Quest1814 was already counted as played and receives no second increment. A defeat/retry branch is available but is not claimed as replayed.

The dedicated QA character used the native primary client in the background, admin travel and elevated combat stats. No direct objective or final reward grants were used. Exact official actor/arrival cells, ordinary-level balance and all alternate replies are not established. Reconstruction uses the local client catalogue and https://www.dofuspourlesnoobs.com/le-quiki-de-tous-les-quikis.html.

Area coverage: 26/36 (72%); project coverage: 873/1976 (44.2%).

## Quest 1836: Perche la-haut - 15/15 objectives

Native QA event timestamps (CET): 2026-12-09T19:26:43 to 2026-12-09T21:00:50. Acceptance and all objectives are recorded; the primary server journal persists completion. Final reward deltas: 5249999 XP and 87960 kamas. Additional reward: item 18565 x5.

The native route includes the blocked climb, borrowed equipment, cliff ascent, observation and return, equipment handover, Jeanne in the cave, elemental fight and final plateau ride. The initial inspection and later cliff passage share element509620. Its pending stayOnMap quest click keeps the native stated element in the map snapshot, so inspection remains available before the route opens without changing the route criterion. Combat evidence records 14 spawned children (15 enemies: 1 -> 2 -> 4 -> 8). Fragments become independent enemies before cleanup and victory evaluation. The encounter uses its roleplay origin (175113220), including when combat moves to battle map 175244804. The native Jeanne attitude 7792 keeps its other effects, including invulnerability 56; only its redundant allied elemental family is suppressed while the authored hostile family is present. The successful encounter followed several interrupted or unsuccessful QA attempts. The final native fight used explicit movement to position the cross, circle and crown spells around the fragments; no extra AP boost or further combat-rule change was introduced for that retry. The native handover created and then consumed orb 18602. Later passage reuse measured zero XP and kamas change. The deployed code had passed all 8,320 tests before the native completion.

The dedicated QA character used the native primary client in the background, admin travel and elevated combat stats. No direct objective or final reward grants were used. Exact official actor/arrival cells, ordinary-level balance and all alternate replies are not established. Reconstruction uses the local client catalogue and https://www.dofuspourlesnoobs.com/perche-la-haut.html.

Area coverage: 27/36 (75%); project coverage: 874/1976 (44.2%).

## Quest 1835: Saharach, territoire verdoyant ? - 10/10 objectives

Native QA event timestamps (CET): 2026-12-09T21:01:12 to 2026-12-09T21:03:58. Acceptance and all objectives are recorded; the primary server journal persists completion. Final reward deltas: 2355863 XP and 32280 kamas. Additional reward: item 18563 x5.

The native route includes Christophe, Pikipak with the language prerequisite, the handover of twenty salaces, Sylvester, the greenhouse barrel encounter, the native document drop and its handover, a native walk completing objective 12141 inside the greenhouse, seeds collected through element 509673, and the final seed handover. The observed seed-stage walk was cell 442 to 443 and continued through the real exit 509652; native re-entry then allowed the seed search. A repeated final dialogue gives no duplicate reward.

The dedicated QA character used the native primary client in the background, admin travel and elevated combat stats. No direct objective or final reward grants were used. Exact official actor/arrival cells, ordinary-level balance and all alternate replies are not established. Reconstruction uses the local client catalogue and https://www.dofuspourlesnoobs.com/saharach-territoire-verdoyant.html.

Area coverage: 28/36 (78%); project coverage: 875/1976 (44.3%).

## Generic quest-title reward payout: engine correction

**Native validation status:** confirmed by the later quest 1838 native validation below; coverage is credited there.

The first native route through quest 1838 paid XP and kamas but did not persist title 214 (Pot de colle). Reward 5610 already contains this title in the native catalogue and its parser was correct. The generic payout omitted title ownership. The existing eligible-reward loop now calls Titles.Grant for the explicit session character, using the existing idempotent ownership manager. XP, kamas, items, emotes and the wardrobe catalogue policy are unchanged.

Five focused checks passed, including the actual final-walk trigger, ownership for the correct character despite an unrelated ambient session, an already-owned title and no repeated payment. The complete release gate passed 8,323 tests with no failures or skipped tests. The resulting binary was deployed by the session operator before this engine-only publication (SHA-256 0BECFB67E56BEDF1E4186D21E7102BF66853973F5414FAEDBE5A395C33725B7E). Native reconnection and the new completion proof remain pending at this commit, so quest 1838 receives no coverage credit here.

The native wardrobe already displayed Pot de colle before ownership because it exposes the complete title catalogue. Seeing this label is not ownership proof. The final quest validation must measure absence before the native reward, persisted ownership afterward, and a repeated walk without a second payment.

## Quest 1838: Sur la piste de Droupik - 4/4 objectives

Native QA event timestamps (CET): 2026-12-09T21:08:53 to 2026-12-09T21:33:15. Acceptance and all objectives are recorded; the primary server journal persists completion. Final reward deltas: 2624999 XP and 43980 kamas. Additional reward: title 214.

The native route records all three Droupik conversations, ordinary key18544 consumed at dungeon103 entry, real victories in the first three Tal Kasha rooms, then objective12165 on the fourth room map176163840. The solo native encounters contained four actual enemy fighters per room; the roleplay group catalogue lists eight entries and is not the observed combat count. An initial full route paid XP and kamas but revealed a missing title: the catalogue and parser already contained title 214, while the generic reward payout omitted its grant. The payout now grants eligible catalogue titles to the explicit session owner through the existing idempotent title manager. After deployment, native key entry, the first three dungeon victories and the final-room walk are replayed. The three earlier Droupik conversations remain recorded under the same native acceptance. Title 214 ownership changes from absent to present in the database across the native quest reward; a repeated walk gives no duplicate reward. The native wardrobe already exposed the complete title catalogue before this quest reward, including Pot de colle (214). Its display is therefore recorded as a UI observation only, not proof that the title was newly unlocked. Ownership is established by the measured quest-reward transition and persistence. The existing wardrobe catalogue policy is unchanged. The generic payout correction passed five focused checks and the complete 8,323-test release gate. Existing quest content is preserved except for any explicitly included correction. One ordinary dungeon key18544 was supplied by QA before native entry; no quest objective or quest reward was granted.

The dedicated QA character used the native primary client in the background, admin travel and elevated combat stats. No direct objective or final reward grants were used. Exact official actor/arrival cells, ordinary-level balance and all alternate replies are not established. Reconstruction uses the local client catalogue and https://www.dofuspourlesnoobs.com/sur-la-piste-de-droupik.html.

Area coverage: 29/36 (81%); project coverage: 876/1976 (44.3%).

## Quest 1796: Forti gives the sniffer before the talk objective closes

Native QA (CET): 2026-12-09T22:20:51 to 2026-12-09T22:21:37. All 11 objectives were replayed from the new acceptance after the repair. Measured reward: 594971 XP, 7980 kamas and 5 x item 18368; repeating the completed dialogue measured [0,0,0].

Opening Forti's conversation previously auto-completed the native talk objective 11721. That immediately hid reply 30089, whose condition requires 11721 to remain pending, before Renyfleur 18330 could be obtained. Reply 30090 simply closes the conversation and was not an alternative path. The new explicit Reply binding closes 11721 on 30088, the existing native item handout. No conversation text, gift amount or engine behavior is changed. The native replay obtained exactly one sniffer, followed the five successive sand traces, won the Louis Malandrin 4672 encounter, returned the sniffer once and completed the final Ovee dialogue. The old partial acceptance is excluded from this proof.

Its already-counted prerequisite 1794 was also replayed through all 15 objectives, the timed trail, actual cave entrance, bone interactions, bait exchange, Ombre Blanche fight and final return. Its measured reward was 594971 XP, 7980 kamas and 5 x item 18411, followed by a repeat with no gain. No new game-content change is attributed to 1794.

Both quests were already counted. The 1796 played lock gains the one explicit Forti binding; all previous locks and both coverage totals remain unchanged. The native client ran in the background with QA travel and elevated combat stats. Quest items came from their actual route actions; no objective or final reward was granted directly. Ordinary-level combat balance is not established. Route references: the local native catalogue, https://www.dofuspourlesnoobs.com/filouterie-epicee.html and https://www.dofuspourlesnoobs.com/l-allegorie-de-la-taverne.html.

## Quest 1806: restore Laure Hion access and the terminal dialogue

Native QA (Paris): 2026-12-10T00:08:42 to 2026-12-10T00:13:37. All 18 objectives are recorded after the latest native acceptance and the primary journal persists completion. Measured final reward: 1985972 XP, 19480 kamas and 5 x item 18362. After completion, the native actor list no longer contains Laure in the mine and the final reply30303 is unavailable. Idarfen reply 30210 opened the normal information page 25165, which was dismissed natively; the mine was then re-entered and Laure remained absent. The completed-route recheck records identical XP, kamas and reward-item quantities; a second final hand-in is not claimed.

The initial route reached the first native bandit victory, then exposed an inaccessible quest actor: Laure Hion (NPC3568) stood at cell300 behind Immortano Piko (NPC3521 at328). The NPC ids, native dialogue and objective11790 were correct; repeated native hover attempts reached the foreground actor instead. The authored placement is moved to native-walkable cell354, with no declared actor or passage collision. This is an inferred restoration placement, not an official measured position. Orientation1 and the exact quest visibility criterion Qa=1806&Qo<11791 are preserved. After reload and map re-entry, the native client received cell354, displayed the name Laure Hion, opened the correct conversation and played replies30289,30288,30287,30286 through objective11790. No coordinate is invented beyond the actual recorded observation.

The route then continued through the mine, the second bandit encounter, Lex Linger's duel and the remaining conversations to the final payment. Three actual quest victories are recorded; their event roster lists describe the configured encounters, not an independent template census of the combat packets. Earlier attempts, including the first completed route whose UI was left broken, are excluded by the new native acceptance. The corresponding played spawn selector changes from300 to354.

That earlier completed route exposed a second content defect: payment request30304 completed11799 and removed Laure before its following question25260 reached the client, which then failed to open another NPC correctly. Reply30304 now keeps its next question without completing; the native terminal reply30303 is restored to25260. That final reply has no next question, so the existing NPC handler closes the dialogue before completing11799. The new full replay measures no reward after30304 while the quest remains active, Laure is visible and30303 is offered. It then measures the single reward on30303 and confirms the dialogue is closed. Only the relocation, these two owned dialogue rows and explanatory notes change; the mine spawn and quest gates are unchanged. The played lock retains30304 and adds the one30303 selector.

Quest1806 was already counted: both coverage totals are unchanged. The separately prepared1816 lock correction remains in the working tree and is not included in this public commit. The native client ran in the background with QA travel and elevated combat statistics; no objective or final quest reward was granted directly. Ordinary-level combat balance and an exact official NPC cell are not established. Route reference: the native catalogue and https://www.dofuspourlesnoobs.com/ne-pas-payer-de-mine.html.

## Quest 1807: restore the farewell, orange pickup and interrupted dish handover

Native QA (Paris): 2026-12-10T00:14:14 to 2026-12-10T00:48:29. All 16 objectives are recorded after the latest native acceptance and persisted completion is verified. Measured final reward: 3971945 XP, 38960 kamas and 3 x item 18358. The completed Eole dialogue is revisited with identical XP, kamas and item quantities.

The route includes all five native El Piko dungeon victories, the actual post-boss room and Laure farewell, the treasurer and tavern witnesses, the house orange pickup, orange-to-dish exchange, hidden return passage, dish handover and ten ordinary waters consumed during interrogation, then Idarfen and Eole. Quest items were obtained and consumed through their native route actions. QA supplied 10 ordinary drinking waters (item311), which the native interrogation consumed. QA also supplied one ordinary El Piko key (item18422), consumed at the native dungeon entrance.

Three content defects were corrected. Laure reply 31577 previously completed 11964 before opening question 26332, while her visibility criterion removes her on that completion. Completion now belongs to native terminal reply 31576, which has no next question; the existing NPC handler closes the conversation first. Both choices keep their exact quest and objective gates, and the cell 298 spawn is unchanged. The replay records Laure and farewell 31576 still visible with 11964 pending after 31577, then completion and a closed dialogue on 31576. Scytus can be opened immediately afterwards. The played lock retains 31577 and adds only 31576.

Orange objective 11972 previously targeted staff 509521 (gfx 30540, cell 261), also used by quest 1818. The corrected target is house prop 509529 (gfx 700617, cell 295) on map 173934340. The actual native click at the recorded 1280-wide point [330, 339] produced one orange 18445. Initial cell-derived clicks did not reach the rendered sprite; the successful native pickup is the validation. The existing prerequisite and one-item grant are unchanged. The existing objective selector remains valid, so no replacement lock is needed for the element.

Pikmama consumes the orange and completes11973 on31604, then gives the dish on31603. Closing between these replies previously left no way to recover the dish. A single resume opening now selects26355 under exactly the existing dish guard Qa=1807&Qo>11973&Qo<11974&PO!18446. No other reply or opening is changed. The native test deliberately closes after the orange handover, reopens26355, receives one dish and verifies a further reopening offers no31603 and creates no second dish. Existing 1815/1819 branches and the played31603 selector are preserved.

Quest 1807 was already counted: both coverage totals remain unchanged. The independent 1816 correction is preserved in its current committed or pending state. Native tests ran in the background with QA travel between hubs and elevated combat statistics; no quest objective or final reward was directly granted. Ordinary-level balance and unplayed alternate dialogue routes are not established. The reconstruction uses the local native catalogue; the report records only the route actually completed.

## Quest 1829: Un ver, ca va. Trop de vers, bonjour les degats!

Native QA (Paris): 2026-12-10T01:22:37 to 2026-12-10T01:34:33. All19 objectives and persisted completion are verified after the latest native acceptance. Measured reward: 4711727 XP, 64560 kamas and5 x item18562, followed by the native Mahandos dialogue with no additional gain.

The route includes the Corporation defense, three damaged-machine recoveries, three parts consumed for the first prototype, three native inventory uses with one-item consumption and an observed experimental machine, two combat tests and a successful final test without combat, then Subelba, Obermar and Mahandos. The defense evidence records at least four distinct enemy actor IDs, an allied actor and two later native wave announcements. These are observed network actors and wave packets; the reported monster templates remain the authored roster, not an independently decoded template census.

The initial defense roster/ally is sourced; exact turn delays were undocumented. The content uses the existing early-next-wave-on-clear behavior with a99-turn fallback. The five smaller encounters use an explicitly reconstructed pair of native sand worms at grade3. Guide descriptions differ on whether damaged-machine encounters are systematic; this restoration uses the systematic route. All five smaller encounters were won in the native replay. Their configured defeat allowance is not claimed as tested. No quest part, prototype, objective or final reward was directly granted.

The publication adds only the selected1829 dialogue branches, eight conditional placements, nineteen bindings and seven fight triggers. Eole and Mahandos retain every pre-existing branch. The sole official-actor change appends the active1829 clause to Mahandos3678 on174854152; cell300 and the pre-existing criterion are preserved. Supplemental cells are reconstruction placements, not claimed official captures. The dedicated client ran in the background with QA hub travel and elevated combat statistics; ordinary-level balance is not established. Quest1829 receives one new coverage credit; its already-counted prerequisite1807 is not recounted.

Area coverage: 30/36; project coverage: 877/1976.

## Quest 1831: Le mystere des vers

Native QA (Paris): 2026-12-10T01:48:35 to 2026-12-10T01:54:42. All 18 objectives and persisted completion follow the latest native acceptance. Measured reward: 4711727 XP, 64560 kamas and 3 x item18566; the completed Mahandos conversation paid nothing again.

The native route includes Sedierta's rescue against the configured Masticroc4729 and Morsquale4730, four distinct sample interactions and one-item receipts, their exact four-item handover, real admission to the five-room Pere Ver dungeon and five actual victories. The boss4726 provided suc18534 through its native drop; the authored post-boss exit175903232 and guardian reply31737 were used before returning it. The transformed Gobball4746 encounter was won with an observed allied actor; its authored ally is Sedierta4769. Template identities for these two scripted rosters are configured, while the proof independently observes hostile/allied actor IDs and teams. These are two scripted encounters and five dungeon battles, not five different fights merely because five reply triggers are authored.

Bento18346 was received through the native dialogue and observed in follower slot27. The escort used 22 consecutive actual client map transitions from173277700 to174852100 with the follower retained at each step, then the handover removed him. No privileged move into the escort destination, quest-item grant, objective grant or direct reward grant is part of this replay. The four sample graphics and source maps come from the native catalogue; additional NPC and landing cells are inferred restoration placements. The dungeon exit map and keeper dialogue are native, while arrival428 and keeper300 are inferred walkable positions. The client ran in the background with QA travel between independent hubs and elevated combat statistics; ordinary-level balance is not established.

QA supplied the recorded ordinary dungeon key18552; actual admission and any key consumption are recorded separately. No quest object was supplied.

Only the selected 1831 dialogue branches, six placements, ten bindings, five scripted-fight reply triggers and dungeon102 exit are added. Existing Mahandos1829/1832/1833 branches and other quests are preserved. Quest1831 receives one new coverage credit; its already-validated prerequisite1829 is not counted again. Sources are the local native quest/item/NPC/dungeon catalogues and the route guides https://www.dofuspourlesnoobs.com/le-mystere-des-vers.html and https://dofus.jeuxonline.info/article/14282/quetes-saharach-deuxieme-partie.

Area coverage: 31/36; project coverage: 878/1976.

## Quest 1831 continuity: retain Mahandos's native next offer

The1831 ending introduced Mahandos3678's line26564, also declared by the native catalogue as the offer for quest1832. Its authored tree contained only farewell31898, so the authored-dialogue guard correctly detected that the next quest could no longer be accepted. The correction adds only native reply31897 with startsQuest1832, params[[34,1832]], beforeQuest1832 and the catalogue criterion Qf=1831&PL>179. The existing farewell, all earlier1829/1831 lines, the opening selection and every other actor are unchanged. No test was suppressed or weakened.

After reload, native observation at 2026-12-10T02:18:30 (Paris) confirms question26564 offers31897 and the original31898, while1832 is neither active nor completed. Normal dialogue closure leaves measured XP, kamas and item18566 unchanged. This checks the availability of the next offer; it does not claim a completed1832 route. The original1831 replay remains fully verified: all18 objectives, five Pere Ver dungeon victories, actual sample and suc transactions, the real Bento escort, reward 4711727 XP/64560 kamas/3x18566 and unchanged repetition.

Both coverage totals and all played selectors remain unchanged. Quest1832 receives no validation credit. The independent pending1816 selector correction and all other working content/engine changes are preserved outside this commit.
