using Jondo.Wakfu.Protocol.Messages;
using Jondo.Wakfu.Protocol.Wire;
using Jondo.Wakfu.Server.Data;
using Jondo.Wakfu.Server.Fights;
using Jondo.Wakfu.Server.World;

namespace Jondo.Wakfu.Tests;

/// <summary>Finds whom to fight and fights it.</summary>
internal sealed partial class StoryPlayer
{
    private const int StrongLevel = 200, Robust = 10_000_000;

    /// <summary>Whether the fight that comes has to be lost.</summary>
    private bool _loses;

    /// <summary>Whether it has been beaten, and does not leave the next one to chance.</summary>
    private bool _hard;

    /// <summary>After how many rounds it gives up finding out how somebody can be hurt.</summary>
    private const int Patience = 12;

    /// <summary>What it skips when a fight takes too long, which chance has a say in.</summary>
    public const string RulesOfAFight = "rules of a fight";

    /// <summary>How many fights it has won.</summary>
    private int _wins;

    private static WireWriter At(WireWriter body, Cell cell) => body.Int(cell.X).Int(cell.Y).Short(cell.Altitude);

    /// <summary>Fights a group of monsters that lives somewhere.</summary>
    /// <param name="kinds">One of these has to be in it; null is whoever.</param>
    /// <param name="world">Where to look first, or where it has to be when nobody is asked for; 0 is anywhere.</param>
    /// <param name="dungeon">Of which it has to be the boss.</param>
    private async Task<bool> HuntAsync(IReadOnlyList<int>? kinds, long world, string why, int dungeon = 0)
    {
        MonsterGroups monsters = _server.Server.Parts.Population.Monsters!;
        bool Wanted(MonsterGroup group) => (kinds is null || group.Monsters.Any(monster => kinds.Contains(monster.Kind.Id))) && (dungeon == 0 || group.Area.Boss != 0 && group.Area.Dungeon == dungeon);
        IEnumerable<MonsterArea> areas = _book.Areas.Concat(monsters.Dungeons!.All.SelectMany(each => monsters.Dungeons.AreasOf(each.World))).Concat(monsters.Territories!.Worlds.Distinct().SelectMany(monsters.Territories.AreasOf));
        List<MonsterArea> there = [.. areas.Where(area => area.Groups > 0 && (dungeon == 0 ? kinds is null ? area.World == world : area.Monsters.Any(kinds.Contains) || kinds.Contains(area.Boss) || kinds.Contains(area.Leader)
            : area.Dungeon == dungeon && area.Boss != 0)).OrderByDescending(area => area.World == world)];
        if (there.Count == 0)
        {
            Try($"for {why} there is no {(dungeon != 0 ? $"boss of dungeon {dungeon}" : kinds is null ? $"monster in {world}" : $"monster {string.Join(',', kinds.Take(5))}")} anywhere");
            return false;
        }

        foreach (MonsterArea area in there.DistinctBy(area => area.World).Take(3))
        {
            if (Here.World != area.World)
                await GoAsync(area.World, area.X, area.Y);
            if (Here.World != area.World)
            {
                Try($"cannot stay in {area.World}: is in {Here.World}");
                continue;
            }

            List<MonsterGroup> groups = [.. monsters.With(Here).Where(Wanted).Take(4)];
            for (int tries = 0; tries < groups.Count + 3; tries++)
            {
                if (tries >= groups.Count)               // chance had none of those today, or all of them where nobody can fight
                    groups.AddRange(await monsters.BringAsync(area with { Groups = 1, Monsters = kinds is null ? area.Monsters : [.. area.Monsters.Concat([area.Boss, area.Leader]).Where(kinds.Contains)], Passing = true }, Here.Copy));
                if (tries >= groups.Count)
                    break;
                MonsterGroup group = groups[tries];
                WorldMonster first = group.Monsters[0];
                await GoAsync(area.World, first.Place.X, first.Place.Y);
                int wins = _wins;
                await SayAsync("FightAttackRequest", At(new WireWriter().Long(first.Id), new Cell(first.Place.X, first.Place.Y, first.Place.Altitude)));
                await SettleAsync();
                if (_wins > wins)
                    return true;
            }

            Try($"the fights with {string.Join(',', groups.SelectMany(group => group.Monsters).Select(monster => monster.Kind.Id).Distinct())} in {area.World} are not won");
        }

        return false;
    }

    /// <summary>Fights to the end the fight it is in.</summary>
    private async Task FightAsync(Fight fight)
    {
        fight.FighterOf(_me)?.SetHealth(Robust, most: true); // whoever plays it comes with others and well dressed
        await SayAsync("FightReadyRequest", new WireWriter().Bool(true));
        await PingAsync();
        if (_loses)
        {
            await SayAsync("FightGiveUpRequest", new WireWriter());
            await PingAsync();
            return;
        }

        if (fight.IsGame)
            await SolveAsync(fight);
        HashSet<(long, Cell)> useless = [];
        for (int left = Unbeaten * 12; left > 0 && !fight.Over && fight.Round < Unbeaten; left--)
        {
            if ((_hard || fight.Round > Patience) && fight.Current?.Id == _me.Character!.Id)
            {
                Fighter[] standing = [.. fight.Fighters.Where(each => each.Team == 1 && each.Alive && each.Summoner is null)];
                _skipped.Add($"{RulesOfAFight}: {string.Join(',', standing.Select(each => each.Who.Breed).Distinct())}");
                foreach (Fighter foe in standing)
                    foe.Fall();                          // what has to be done to hurt them is for the tests of the monsters
                _hard = false;
                await SayAsync("FighterTurnEndRequest", new WireWriter().Long(_me.Character.Id).Short(fight.Round));
                await PingAsync();
                continue;
            }

            if (fight.FighterOf(_me) is not { Alive: true } me || fight.Current != me)
            {
                _server.Clock.Advance(TimeSpan.FromSeconds(5));
                await PingAsync();
                continue;
            }

            if (!await ActAsync(fight, me, useless))
            {
                useless.Clear();
                await SayAsync("FighterTurnEndRequest", new WireWriter().Long(me.Id).Short(fight.Round));
                await PingAsync();
            }
        }

        if (!fight.Over)
        {
            Try($"nobody wins after {fight.Round} rounds against {string.Join(',', fight.Fighters.Where(each => each.Team == 1 && each.Alive).Select(each => $"{each.Who.Breed} ({each.Health})"))}");
            await SayAsync("FightGiveUpRequest", new WireWriter());
            await PingAsync();
        }
        else if (_server.Said.Any(line => line.StartsWith($"fight {fight.Id} ends") && line.Contains(", won")))
            _wins++;
        else
        {
            _hard = true;
            Try($"beaten in {fight.Round} rounds by {string.Join(',', fight.Fighters.Where(each => each.Team == 1).Select(each => each.Who.Breed))} at level {Experience.LevelAt(_me.Character!.Experience)}");
            if (Experience.LevelAt(_me.Character.Experience) < StrongLevel)
            {
                _notes.Add($"level {StrongLevel} to win a fight");
                _me.Character = _me.Character with { Experience = Experience.Of(StrongLevel) };
                _server.Store.Save(_me.Character);
            }
        }


        await SayAsync("FightLeft", new WireWriter());
        await PingAsync();
    }

    /// <summary>Hurts somebody or goes where it can; false when nothing more can be done this turn.</summary>
    private async Task<bool> ActAsync(Fight fight, Fighter me, HashSet<(long, Cell)> useless)
    {
        List<Fighter> foes = [.. fight.Fighters.Where(each => each.Team != me.Team && each.Alive && each.CarriedBy is null).OrderBy(each => Arena.Distance(me.Cell, each.Cell))];
        FightSpell[] spells = [.. me.Castable.Where(spell => spell.Hurts && !spell.IsItem).OrderByDescending(spell => spell.Power)];
        foreach (Fighter foe in foes)
            foreach (FightSpell spell in spells)
                if (!useless.Contains((spell.Uid, foe.Cell)) && fight.CanCast(me, spell, me.Cell, foe.Cell))
                {
                    (int points, int health, Cell cell) = (me.ActionPoints, foe.Health + foe.Armor, foe.Cell);
                    await SayAsync("FightSpellCastRequest", At(new WireWriter().Long(me.Id).Long(spell.Uid), foe.Cell));
                    await PingAsync();
                    if (me.ActionPoints == points || foe.Alive && foe.Health + foe.Armor >= health)
                        useless.Add((spell.Uid, cell));
                    return true;
                }

        if (me.MovementPoints <= 0 || foes.Count == 0)
            return false;
        Dictionary<Cell, IReadOnlyList<Cell>> ways = new() { [me.Cell] = [me.Cell] };
        Queue<Cell> open = new([me.Cell]);
        while (open.TryDequeue(out Cell at))
            if (ways[at].Count <= me.MovementPoints)
                foreach (Cell next in fight.Arena.Around(at))
                    if (fight.IsFree(next) && !ways.ContainsKey(next))
                    {
                        ways[next] = [.. ways[at], next];
                        open.Enqueue(next);
                    }

        Cell? good = ways.Keys.Where(cell => cell != me.Cell && foes.Any(foe => spells.Any(spell => !useless.Contains((spell.Uid, foe.Cell)) && fight.CanCast(me, spell, cell, foe.Cell)))).OrderBy(cell => ways[cell].Count).Select(cell => (Cell?)cell).FirstOrDefault();
        if (good is null)
        {
            int Far(Cell cell) => foes.Min(foe => fight.Arena.Way(cell, foe.Cell, taken => taken != foe.Cell && !fight.IsFree(taken))?.Count ?? 1000 + Arena.Distance(cell, foe.Cell));
            Cell near = ways.Keys.OrderBy(cell => Arena.Distance(cell, foes[0].Cell)).Take(12).MinBy(Far);
            if (near != me.Cell && Far(near) < Far(me.Cell))
                good = near;
        }

        if (good is not { } goal)
            return false;
        Cell before = me.Cell;
        WireWriter path = new WireWriter().Long(me.Id);
        foreach (Cell cell in ways[goal])
            At(path, cell);
        await SayAsync("FighterPathRequest", path);
        await PingAsync();
        return me.Cell != before;
    }

    /// <summary>Plays a game of crates.</summary>
    private async Task SolveAsync(Fight fight)
    {
        Fighter me = fight.FighterOf(_me)!;
        Try($"a game with {string.Join(',', me.Castable.Select(spell => $"{spell.Id}:{spell.MinRange}-{spell.MaxRange}"))}");
        await SayAsync("FightGiveUpRequest", new WireWriter());
        await PingAsync();
    }
}
