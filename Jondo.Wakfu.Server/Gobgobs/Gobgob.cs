using Jondo.Wakfu.Protocol.Messages;

namespace Jondo.Wakfu.Server.Gobgobs;

/// <summary>A creature that an Osamodas has captured.</summary>
/// <param name="Kind">Its row in the table of monsters.</param>
/// <param name="Name">Empty until its client gives it one.</param>
public sealed record Captive(int Place, int Kind, string Name);

/// <summary>
/// The Gobgob of an Osamodas: the creatures it has captured, each in a place of its own, and the one it calls. The player
/// changes it in its window and the fight in its own time, so each change is whole and kept at once.
/// </summary>
public sealed class Gobgob(long owner, IReadOnlyList<Captive> creatures, int chosen, IWakfuGobgobs store)
{
    /// <summary>How many creatures there is room for, whatever its level.</summary>
    public const int Places = 10;

    private readonly Lock _gate = new();
    private IReadOnlyList<Captive> _creatures = creatures;

    public int Chosen { get; private set; } = chosen;
    public IReadOnlyList<Captive> Creatures => _creatures;

    /// <summary>How many places are empty.</summary>
    public int Room => Places - _creatures.Count;

    public GobgobSheet Sheet => new([.. _creatures.Select(each => (each.Place, each.Kind, each.Name))], Chosen);

    public Captive? At(int place) => _creatures.FirstOrDefault(each => each.Place == place);

    public bool Has(int kind) => _creatures.Any(each => each.Kind == kind);

    /// <summary>Takes in a creature, only one of each kind.</summary>
    /// <returns>Its place, the first empty one; null when it does not fit.</returns>
    public int? Add(int kind)
    {
        lock (_gate)
        {
            if (Room == 0 || Has(kind))
                return null;
            int place = Enumerable.Range(0, Places).First(each => At(each) is null);
            Keep([.. _creatures, new Captive(place, kind, "")], Room == Places ? place : Chosen);
            return place;
        }
    }

    public bool Rename(int place, string name)
    {
        lock (_gate)
        {
            if (At(place) is null)
                return false;
            Keep([.. _creatures.Select(each => each.Place == place ? each with { Name = name } : each)], Chosen);
            return true;
        }
    }

    public bool Choose(int place)
    {
        lock (_gate)
        {
            if (At(place) is null)
                return false;
            Keep(_creatures, place);
            return true;
        }
    }

    /// <summary>Lets a creature go; if it was the one to be called, the client goes on to the last there is.</summary>
    public bool Release(int place)
    {
        lock (_gate)
        {
            if (At(place) is null)
                return false;
            IReadOnlyList<Captive> left = [.. _creatures.Where(each => each.Place != place)];
            Keep(left, place == Chosen ? left.Select(each => each.Place).DefaultIfEmpty(0).Max() : Chosen);
            return true;
        }
    }

    private void Keep(IReadOnlyList<Captive> now, int chosen)
    {
        (_creatures, Chosen) = ([.. now.OrderBy(each => each.Place)], chosen);
        store.Save(owner, _creatures, Chosen);
    }
}
