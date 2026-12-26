using Jondo.Wakfu.Protocol.Wire;

namespace Jondo.Wakfu.Protocol.Messages;

/// <summary>What an Osamodas keeps in its Gobgob, as its own client is told when it comes into the world.</summary>
/// <param name="Creatures">The place of each one, its row in the table of monsters and its name; without one the client gives it its own.</param>
/// <param name="Chosen">The place of the one it calls to its fights.</param>
public sealed record GobgobSheet(IReadOnlyList<(int Place, int Kind, string Name)> Creatures, int Chosen)
{
    public void Write(WireWriter writer)
    {
        writer.Byte(Creatures.Count);
        foreach (var (place, kind, name) in Creatures)
            writer.Byte(place).Short(kind).Short(1).Text(name); // one of each
        writer.Byte(Chosen);
    }
}

/// <summary>Which creatures of a Gobgob can be called, and who each one was in the fight; the client has the rest.</summary>
/// <param name="Places">One for each place, the empty ones too.</param>
public sealed record GobgobUpdate(long CharacterId, IReadOnlyList<(bool Ready, long FighterId)> Places) : IToClient
{
    public const long Nobody = -1;

    public void Write(WireWriter writer)
    {
        writer.Long(CharacterId).Int(Places.Count);
        foreach (var (ready, fighter) in Places)
            writer.Bool(ready).Long(fighter);
    }
}

/// <summary>A creature of the Gobgob gets a name.</summary>
/// <param name="ByPlayer">Whether the player has written it; if not it is the one of its kind, in the language of its client.</param>
public sealed record GobgobNameRequest(long CharacterId, int Place, string Name, bool ByPlayer)
{
    public static GobgobNameRequest Read(WireReader body) => new(body.Long(), body.Byte(), body.ShortText(), body.Bool());
}

/// <summary>The creature that is called from now on.</summary>
public sealed record GobgobChooseRequest(long CharacterId, int Place)
{
    public static GobgobChooseRequest Read(WireReader body) => new(body.Long(), body.Byte());
}

/// <summary>A creature is let go for good.</summary>
public sealed record GobgobReleaseRequest(int Place, long CharacterId)
{
    public static GobgobReleaseRequest Read(WireReader body) => new(body.Byte(), body.Long());
}
