# Native background QA: deliberate End Turn

The native client occasionally sends a FightTurnFinishRequest with IsAfk=true even after a deliberate UI action in a background window. The existing local-only QA clock ignores unsolicited AFK passes, which can leave a test waiting for the 120-second timer. Ordinary players must retain their original behavior.

## Design

Only the explicitly configured local, solo PvM QA character receives a ticket for an announced turn. The ticket identifies the fight, round, turn slot, character and a fresh nonce. The native client, when launched with the existing trusted QA input opt-in and local emulator connection, accepts the `endturn` command only with the window in the background and the visible live End Turn button enabled. It reads the ticket and acknowledges it before dispatching the actual UI action. The shared path is under the configured emulator root, Runtime/native-qa-turn, because portable launcher profiles may have different AppData directories.

The server still handles the original client's ordinary FightTurnFinishRequest. A false AFK flag behaves as before. A true flag for the selected QA character is accepted only when a matching one-shot acknowledgement is less than 2.5 seconds old. The acknowledgement is consumed and the ticket invalidated. Wrong or expired tickets, another fight/round/slot/character, a real unattended timer, other players, PvP and group fights do not acquire QA privileges. No quest, damage, rewards or victory are injected.

The local combat runner calls `endturn` only during its own actual turn and waits for a server turn transition. If the Toolkit event is not delivered, it performs one virtual-mouse click on the same visible End Turn button, only while the original acknowledgement is still pending and the same turn has not advanced. It fails rather than claiming a transition on an unconfirmed command. The physical mouse/keyboard and OS window focus are untouched. The fallback is needed on some native UI states.

### Independent solo test clients

The local server configuration can list additional independent solo characters in `independentSoloCharacters`, an array of objects with positive `accountId` and `characterId`. Each account and character must be distinct from all other configured QA identities. These accounts use the same local-only PvM eligibility and have separate `Runtime/native-qa-turn/<accountId>` tickets. The original account and explicitly configured party continue to use their existing ticket path. Independent solo clients require the matching launcher and JondoFix builds.

## Verification (7 December 2026)

- 35/35 targeted regression tests passed (ticket freshness, one-shot consumption, wrong identity/turn, local opt-in, ordinary AFK behavior, focus ownership, portable root).
- JondoFix Release build succeeded with no compiler warnings or errors. Server local QA build succeeded; the full release test gate was not rerun for this local QA iteration.
- Both components were deployed to the primary test installation with backups and verified binary hashes. Earlier probes exposed portable-profile separation and the sibling layout of the End Turn label/button; those were corrected.
- Actual native client, single-monster Astrub fight, five consecutive verified turn transitions: 0.188, 0.156, 0.140, 0.578, 0.703 seconds (mean 0.353 s). Four AFK-marked requests in that series were accepted with the explicit acknowledgement, as verified in the server log. These figures measure command to server transition, not all opponent animations or the total duration of a fight.
- The encounter was then won through normal spell casting. The quest journal remained unchanged. No claim of additional quest completion is made.
