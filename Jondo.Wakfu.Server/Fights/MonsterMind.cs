using Jondo.Wakfu.Protocol.Messages;

namespace Jondo.Wakfu.Server.Fights;

/// <summary>Hits the nearest enemy it can reach, approaching one first if necessary.</summary>
public static class MonsterMind
{
    public static void Play(Fight fight, Fighter self)
    {
        bool mayApproach = true;
        int left = MostCasts;
        while (left > 0 && !fight.Over && self.Alive && !self.Gone)
        {
            // A blow can remove a target, move it or use up the casts allowed on it.
            var (enemy, spell) = Choose(fight, self);
            if (enemy is null)
                return;
            if (spell is not null)
            {
                var before = (self.ActionPoints, self.MovementPoints, self.WakfuPoints);
                if (!fight.CastResolved(self, spell, enemy.Cell))
                    return;
                left--;
                // Reactions can refund the entire cost. Never repeat an unbounded cast for free.
                if (spell.PerTurn == 0 && spell.Cooldown == 0 && spell.PerTarget == 0
                    && self.ActionPoints >= before.ActionPoints && self.MovementPoints >= before.MovementPoints && self.WakfuPoints >= before.WakfuPoints)
                    return;
            }
            else if (mayApproach && self.MovementPoints > 0 && !self.Has(FightProperty.DoesNotMove))
                Approach(fight, self, enemy);
            else
                return;
            mayApproach = false;
        }
    }

    private static (Fighter? Enemy, FightSpell? Spell) Choose(Fight fight, Fighter self)
    {
        Fighter? nearest = null;
        foreach (Fighter enemy in fight.Fighters.Where(other => other.Alive && !other.Gone && other.Team != self.Team)
                     .OrderBy(other => Arena.Distance(self.Cell, other.Cell)))
        {
            nearest ??= enemy;
            if (Best(fight, self, self.Cell, enemy.Cell) is { } spell)
                return (enemy, spell);
        }
        return (nearest, null);
    }
    /// <summary>How often a monster acts in a turn at the most: some of their spells give back what they cost, and would go on for ever.</summary>
    private const int MostCasts = 20;

    private static FightSpell? Best(Fight fight, Fighter self, Cell from, Cell target) =>
        self.Has(FightProperty.CannotCast) ? null : self.Who.Spells
            .Select(spell => fight.ResolveCast(self, spell, target))
            .Where(spell => spell.Hurts && Limited(spell) && fight.CanCast(self, spell, from, target))
            .MaxBy(spell => spell.Power / (spell.Cost + 1.0));

    // A conditional cast may cost movement or Wakfu instead of action points.
    private static bool Limited(FightSpell spell) =>
        spell.Cost > 0 || spell.MovementCost > 0 || spell.WakfuCost > 0 || spell.PerTurn > 0 || spell.Cooldown != 0;

    /// <summary>Walks towards the enemy only as far as it takes to reach it with something.</summary>
    private static void Approach(Fight fight, Fighter self, Fighter enemy)
    {
        IReadOnlyList<Cell>? way = fight.Arena.Way(
            self.Cell, enemy.Cell, cell => cell != enemy.Cell && !fight.IsFree(cell));
        if (way is null)
            return;
        List<Cell> steps = [.. way.Take(way.Count - 1)];
        int enough = steps.FindIndex(cell => Best(fight, self, cell, enemy.Cell) is not null);
        fight.Walk(self, enough < 0 ? steps : steps[..(enough + 1)]);
    }
}
