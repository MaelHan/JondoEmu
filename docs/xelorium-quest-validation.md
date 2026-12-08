# Xelorium native validation — 8 December 2026

The existing ledger remains **26/28 (93%)** in Xelorium and **734/1976 (37.1%)** overall. This checkpoint does not count already credited quests twice, nor count incomplete quests as completed.

## Native client evidence

The local test character Tebesvalidation (boosted combat statistics, QA map travel shortcuts) was operated through the background native-client bridge. No quest state or quest item was directly granted for this run.

- **1591, C'est ton destin**: accepted through Doc Emiette Borgne; collected all five Tempax eggs (15870) using the actual interactive objects on five maps; returned them, with five eggs removed. Journal completion persisted. Rewards observed: 809,108 XP, 8,390 kamas, 20 Orichors (15206), five pixels (15730). Already counted by the historical ledger.
- **1592, Retour vers le present**: accepted; Docteur Hou's reply 22951 completed objective 9145 and yielded the sonic screwdriver (15871). Major Qiu was absent from map 130023939: the authored spawn required quest 2063 only. After preserving that condition and adding the exact 1592 objective window, the primary server reloaded content (1707 ms), Qiu appeared, native reply 22952 completed objective 9146, and the bag of spare parts (15872) was obtained. Both duplicate item-giving replies were removed. The next conversation at Doc Emiette Borgne was not completed in this run; the journal remains on step 2212 with objectives 9145 and 9146 done. No end-to-end claim is made for 1592.
- **1595, Aujourd'hui a jamais**: accepted via Elvis Irr (reply 22795), step 2215; not completed.

## Source correction awaiting native combat replay

For quest 1601 (Les sables du temps), Elvis Irr's fight (NPC 2687, map 143397377, reply 23175, monster 3877) is now explicitly solo, consistent with the quest walkthrough. This change is covered by a content test but its fight has not yet been replayed in the native client. Quest 1582 (La verite est au fond du puits) and 1601 remain outside the completed count.

## Regression checks

24 targeted .NET tests passed, zero failed, including the new Xelorium spawn, duplicate-dialogue and solo-fight checks, existing played-content locks, and the Silvosse and Fallanster visibility tests. Both NPC content fixes were deployed to the primary runtime and tested after the normal administrator reload. The solo fight correction is source-only at this checkpoint.

Walkthrough references: [Retour vers le present](https://www.dofuspourlesnoobs.com/retour-vers-le-preacutesent.html), [Les sables du temps](https://www.dofuspourlesnoobs.com/les-sables-du-temps.html).


## Follow-up native validation (8 December, 08:14?08:19)

Quest **1592 (Retour vers le present)** completed 5/5. A normal return to character selection and re-entry cleared the native interaction blockage, without editing quest flags. The Doc consumed the spare-parts bag (9147), two genuine victories yielded ten memory fragments (15879), and the final handovers (9148, 9149) consumed all ten. The persisted journal records completion at 08:14:30, with 1,618,217 XP, 16,780 kamas, 20 Orichors (15206) and five items 15729. This is a replay of a historically credited prerequisite, not another addition to the area or global total. The observed fragment drop was two per eligible monster in these two battles; exact loot-rate parity has not been independently established.

Quest **1595 (Aujourd'hui a jamais)**: five of 22 objectives (9158?9162) validated. The previous bindings put all three arms-crate inspections on the soap/explosives workbench 486770. The [walkthrough screenshot](https://www.dofuspourlesnoobs.com/aujourdhui-agrave-jamais.html) and the native map catalogue instead locate the crate at element 486662, cell 444. The server content was backed up and reloaded (1561 ms); the native map declared the crate with skill 114 and the first actual click completed 9158. Rita's dialogue, Elvis's report, the prison passage and the skeleton then completed 9159?9162. The second and third inspection bindings point to the same crate but still need their own native replay.

Unrelated roaming mobs were repeatedly present in the supposedly peaceful outpost rooms, intercepting NPC clicks and causing real fights. The map data labels those interiors as outdoor. A source change adds explicit spawn vetoes to four outpost rooms (145228295, 145228299, 145229319, 145229323), without suppressing outdoor hunting or scripted encounters. All 40 targeted tests passed; the veto is not yet verified in the primary native client. Xelorium remains 26/28; global coverage remains 734/1976.
