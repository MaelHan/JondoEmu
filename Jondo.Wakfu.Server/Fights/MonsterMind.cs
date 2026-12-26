using Jondo.Wakfu.Protocol.Messages;

namespace Jondo.Wakfu.Server.Fights;

/// <summary>Hits a visible enemy, moving to a firing position if necessary.</summary>
public static class MonsterMind
{
    // A hard limit even if two different spells keep paying for each other.
    private const int MostCasts = 20;

    public static void Play(Fight fight, Fighter self)
    {
        bool moved = false;
        int left = MostCasts;
        while (left > 0 && !fight.Over && self.Alive && !self.Gone)
        {
            // A blow can remove a target, swap teams or replace the caster's entire deck.
            Fighter[] enemies = [.. fight.Fighters.Where(other => other.Team != self.Team && other.Alive && !other.Gone
                && other.CarriedBy is null && other.Visible).OrderBy(other => Arena.Distance(self.Cell, other.Cell))];
            if (enemies.Length == 0)
                return;
            List<(Cell Target, FightSpell Spell)> options = [];
            if (Choose(fight, self, enemies, options) is { } shot)
            {
                var (target, spell) = shot;
                var before = (self.ActionPoints, self.MovementPoints, self.WakfuPoints);
                if (!fight.CastResolved(self, spell, target))
                    return;
                left--;
                // Reactions can refund the entire cost. Never repeat an unbounded cast for free.
                if (spell.PerTurn == 0 && spell.Cooldown == 0 && spell.PerTarget == 0
                    && self.ActionPoints >= before.ActionPoints && self.MovementPoints >= before.MovementPoints && self.WakfuPoints >= before.WakfuPoints)
                    return;
            }
            else
            {
                if (moved || self.MovementPoints <= 0 || self.Has(FightProperty.DoesNotMove)
                    || !Reposition(fight, self, options, enemies[0], pursue: left == MostCasts))
                    return;
                moved = true;
            }
        }
    }

    private static (Cell Target, FightSpell Spell)? Choose(Fight fight, Fighter self, Fighter[] enemies, List<(Cell Target, FightSpell Spell)> options)
    {
        if (self.Has(FightProperty.CannotCast))
            return null;
        FightSpell[] spells = [.. self.Castable.Where(spell => spell.Hurts)];
        foreach (Fighter enemy in enemies)
        {
            FightSpell? best = null;
            foreach (FightSpell known in spells)
            {
                var spell = fight.ResolveCast(self, known, enemy.Cell);
                if (!Limited(spell) || spell.OnFreeCellOnly || spell.Cost > self.ActionPoints || spell.WakfuCost > self.WakfuPoints
                    || spell.MovementCost > self.MovementPoints || !self.HasLeft(spell, enemy.Cell))
                    continue;
                if (fight.CanCast(self, spell, self.Cell, enemy.Cell))
                {
                    if (best is null || spell.Power / (spell.Cost + 1.0) > best.Power / (best.Cost + 1.0))
                        best = spell;
                }
                else if (spell.MovementCost < self.MovementPoints)
                    options.Add((enemy.Cell, spell));
            }
            if (best is not null)
                return (enemy.Cell, best);
        }
        return null;
    }

    private static bool Limited(FightSpell spell) =>
        spell.Cost > 0 || spell.MovementCost > 0 || spell.WakfuCost > 0 || spell.PerTurn > 0 || spell.PerTarget > 0 || spell.Cooldown != 0;

    private sealed record Step(Cell Cell, int Action, int Movement, Step? Previous);

    // Visit positions in order of movement cost, including lock. Reuse the resolved
    // costs for planning. Reconsider them after the actual walk and its triggers.
    private static bool Reposition(Fight fight, Fighter self, List<(Cell Target, FightSpell Spell)> options, Fighter nearest, bool pursue)
    {
        Dictionary<Cell, int> actionLeft = [];
        PriorityQueue<Step, (int, int)> open = new();
        if (options.Count > 0)
            open.Enqueue(new Step(self.Cell, self.ActionPoints, self.MovementPoints, null), (0, 0));
        while (open.TryDequeue(out var here, out _))
        {
            // Earlier visits had at least as many MP. Keep a second path only if it saves AP.
            if (actionLeft.TryGetValue(here.Cell, out int seen) && seen >= here.Action)
                continue;
            actionLeft[here.Cell] = here.Action;
            if (here.Previous is not null && options.Any(o => o.Spell.Cost <= here.Action && o.Spell.MovementCost <= here.Movement
                && fight.CanCast(self, o.Spell, here.Cell, o.Target)))
            {
                List<Cell> path = [];
                for (Step? step = here; step is not null; step = step.Previous)
                    path.Add(step.Cell);
                path.Reverse();
                return fight.Walk(self, path);
            }
            if (here.Movement == 0)
                continue;
            var loss = fight.LossAt(self, here.Cell);
            int ap = here.Action - loss.Action, mp = here.Movement - 1 - loss.Movement;
            if (ap < 0 || mp < 0)
                continue;
            foreach (Cell next in fight.Arena.Around(here.Cell))
                if (fight.IsFree(next) && (!actionLeft.TryGetValue(next, out int left) || left < ap))
                    open.Enqueue(new Step(next, ap, mp, here), (-mp, -ap));
        }

        return pursue && fight.Arena.Way(self.Cell, nearest.Cell, cell => cell != nearest.Cell && !fight.IsFree(cell)) is { Count: > 2 } way
            && fight.Walk(self, way.Take(way.Count - 1).ToList());
    }
}
