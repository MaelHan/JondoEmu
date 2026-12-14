# PTS 14 December 2026 — tutorial combat, playerbot parties and monster rewards

## Report and root cause

The native DOFUS Unity tutorial on map `241438721` displayed the Puch
(monster template `2785`, reported group `-2000027`) but an attack
could be rejected as **premature** while the character was still recorded at
quest `2502`, step `3163` through `3167`. These first five objectives
(`19163`–`19167`) are client-owned free-text instructions. The client
sometimes allows the fight to be clicked before their `idw` confirmations
arrive. The warning that passive Puch monster 2785 has no spell does **not**
by itself explain why the fight was refused.

The attack handler now starts the eligible tutorial quest if not yet created,
then advances only these five *verified* free-text instructions through the
ordinary quest tick, save and client event paths. It never credits Puch or
Gobball combat victory without a finished battle, never skips steps 3168+
and leaves non-tutorial fights untouched.

## Playerbots

- The real matchmaking dungeon reserve chooses a specialist healer first
  (Eniripsa, then Foggernaut or Sadida) if the human party does not
  already include one. It then prefers a frontliner and distinct damage
  classes, respecting existing levels, dungeon access, key requirements,
  active members and group commitments. It does not create a fictitious
  group or override human-only party choice; if no legal healer is available,
  the reserve does not pretend a valid party was formed.
- Temporary player-created dungeon room companions reuse an eligible
  healer character or, when an unused reserved account is available, create
  a native Eniripsa rather than blindly adding another damage dealer.
- Native craftable equipment selection now varies deterministically by bot
  identity, stays within equipment level restrictions and preserves
  at least 78% of the ideal outfit's rating; hats, cloaks and sets are not
  uniformly identical. Real cosmetic collections and measured client skins
  provide varied hats, cloaks and costumes. Genuine, level-appropriate
  mounts are used by a minority of sufficiently advanced bots, with most
  remaining on foot. Their gifted gear/mounts are not listed for sale.
- No fake skins, inaccessible quest-gated item templates or forged combat
  equipment are generated.

## Optional random monster loot

The extra, **non-official** `RandomLoot` feature formerly rolled on every
monster (with 2–5 bonus items per hit), allowing Dofus, legendary items
and perfect AP/MP exos. It now rolls **once per winning fight** for **at most
one bonus item** with **at most 2% chance**, regardless of temporary
prospecting, challenge or event boosts. That item's rarity distribution is
90.9% ordinary consumable, 8% standard equipment, 1% cosmetic and 0.1%
mount/pet. Bonus Dofus/legendary/perfect-exo rates are now zero. Normal
monster drop tables and quest rewards remain untouched; servers that keep
the optional feature off still have no such bonus drops.

## PTS release safety

The versioned PTS builder, packager and tests have been updated to
**require** a compiled Playerbots server module and manifest in every
immutable release, alongside the existing Heroes and Headhunters modules.
A missing Playerbots module now rejects release packaging.

## Validation scope

Focused automated test suites cover the Puch gate, normal combat quest
separation, randomized bonus loot frequencies, item level restrictions,
visual loadout variety, and healer/role composition and lobby admission.
The release must additionally pass the full immutable PTS build gate.
The graphical native-client Puch fight, healer AI combat quality and
pixel-level cosmetic/mount parity require explicit in-game verification
before being described as complete.

No player credentials, local accounts, PTS databases or machine-specific
ports are part of this source contribution.
