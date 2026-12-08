# Kingdom of Amakna — quest 2487 restoration draft (2026-12-08)

Baseline: JondoEmu v1.0.61, public merge 95462b9. Kingdom of Amakna remains **36/38** and overall coverage **847/1976**. No played-quest lock or README completion counter changed. This branch is a reviewable draft, not a production deployment.

## Implemented in the draft

Quest 2487, Cultures et turpitudes: acceptance and temple dialogue; three field escort maps; two protected wave fights, including retry replies; Gobergine's 100,000-kama and alternative juice paths, with inventory/payment checks and character-specific phase marks; the return conversation with Simple; Grobe gardener introduction; a candidate hut interaction; six independent deliveries of twenty resources; gardener's quiz, five-minute wrong-answer penalty and compost grant; the return to Simple, spirit reveal, controllable ally in the garden gnome fight, Silvosse's judgement and the final temple report.

A reusable NPC harvest handler and content file implement 30 sites across six regions. It reserves a site before granting anything, uses the real inventory system for 1–2 resources or a solo encounter with 2–4 resources on victory, releases a site after a lost fight, prevents a duplicate fight reward, and imposes a 20-minute character/map/NPC-specific cooldown. Grobe sites require alteration 88. The content is disabled by the quest's actual objective/phase gates for other characters.

## Regression evidence

- Content/Quests tests: 928 passed, 0 failed (including three new harvest tests).
- Harvest tests cover independent characters/sites, the exact cooldown boundary, duplicate fight completion, loss recovery, all 30 configured sites and six item IDs, and the ghost alteration requirement.
- The primary server was not restarted or modified. The existing background native QA client was reachable, but all four dedicated Tebes QA characters lacked the prerequisite quest records. No quest progression was injected.

## Outstanding native validation / known draft limitations

- All reply ordering and inferred NPC cells must be checked in the native client. In particular, hut candidate 534911 and the mine floor at 207619084 are not visually verified.
- Exact harvest encounter probability is not captured: 50% is a draft parameter. Cooldowns are kept in process memory, survive relog, and reset on a server restart. Reappearance currently relies on a refreshed actor snapshot; automatic appearance while standing still and pact hints are not implemented.
- Simple's round-12 victory behavior in the protection fights is not explicitly implemented by this patch; the native starting spell may provide it, which must be checked. All three combat outcomes, actual reward 7015, persistence and reconnect paths require end-to-end testing.
- Quest 2488 (Qui nous protège du Protecteur ?) remains to be restored and tested, with prerequisites 2487 and 2423.
- Do not merge this draft as a completed area or raise coverage until both quests have been completed with observed rewards in the native client. No claims of native completion are made here.

Reference for the mechanics: https://www.dofuspourlesnoobs.com/cultures-et-turpitudes.html . Template IDs are derived from the local client catalogue and read-only world database; no guide images or dialogue text are included.
