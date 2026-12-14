using System;
using System.Collections.Generic;
using System.Linq;

namespace Jondo.Unity.Server.Bots;

/// <summary>
/// Role composition for native random dungeon recruitment. The strongest available
/// healer is chosen before filling damage slots; owners and accepted party members
/// are never replaced. Input order is the existing access/level priority.
/// </summary>
internal static class PlayerbotPartyComposition
{
    internal static bool IsHealer(int breed) => breed is 7 or 15 or 10;
    internal static bool IsFrontliner(int breed) => breed is 1 or 11 or 12 or 14 or 18;

    // Eniripsa is a specialist healer, Foggernaut and Sadida are backups.
    private static int HealerRank(int breed) => breed switch
    {
        7 => 0,
        15 => 1,
        10 => 2,
        _ => int.MaxValue,
    };

    internal static IReadOnlyList<T> Select<T>(IEnumerable<T> orderedCandidates,
        IEnumerable<int> existingBreeds, int slots, Func<T, int> breedOf) where T : class
    {
        if (slots <= 0) return Array.Empty<T>();
        var candidates = orderedCandidates.ToList();
        var party = existingBreeds.ToList();
        var result = new List<T>(slots);

        void Take(T bot)
        {
            result.Add(bot);
            party.Add(breedOf(bot));
            candidates.Remove(bot);
        }

        // Do not knowingly finalize a group without at least one healer.
        if (!party.Any(IsHealer))
        {
            var healer = candidates
                .Select((bot, index) => (bot, index))
                .Where(x => IsHealer(breedOf(x.bot)))
                .OrderBy(x => HealerRank(breedOf(x.bot)))
                .ThenBy(x => x.index)
                .Select(x => x.bot).FirstOrDefault();
            if (healer == null) return Array.Empty<T>();
            Take(healer);
        }

        if (result.Count < slots && !party.Any(IsFrontliner))
        {
            var tank = candidates.FirstOrDefault(b => IsFrontliner(breedOf(b)));
            if (tank != null) Take(tank);
        }

        // Fill remaining spaces without stacking the same class. Keep the
        // pre-ranked dungeon-access and level ordering as the final tiebreaker.
        while (result.Count < slots && candidates.Count > 0)
        {
            var chosen = candidates
                .Select((bot, index) => (bot, index))
                .OrderBy(x => party.Count(p => p == breedOf(x.bot)))
                .ThenBy(x => IsHealer(breedOf(x.bot)) ? 1 : 0)
                .ThenBy(x => x.index)
                .First().bot;
            Take(chosen);
        }

        return result;
    }
}
