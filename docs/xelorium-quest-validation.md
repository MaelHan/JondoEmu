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
