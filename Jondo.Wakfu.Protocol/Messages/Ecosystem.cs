using Jondo.Wakfu.Protocol.Wire;

namespace Jondo.Wakfu.Protocol.Messages;

/// <summary>How many monsters of each family and how many resources of each sort there are in the territory a player is in.</summary>
/// <param name="Territory">Its number.</param>
public sealed record Ecosystem(int Territory, IReadOnlyDictionary<int, int> Monsters, IReadOnlyDictionary<int, int> Resources) : IToClient
{
    /// <summary>Trees, crops and plants: the panel has a place for each, and with one kind more it shows nothing.</summary>
    private static readonly int[] Shown = [1, 2, 10];

    public void Write(WireWriter writer)
    {
        writer.Int(Territory);
        foreach (byte[] list in new[] { Pack(Monsters), Pack(Resources.Where(each => Shown.Contains(each.Key))) })
            writer.Int(list.Length).Raw(list);
    }

    private static byte[] Pack(IEnumerable<KeyValuePair<int, int>> counts)
    {
        List<KeyValuePair<int, int>> sorted = [.. counts.OrderBy(each => each.Key)];
        WireWriter list = new WireWriter().Int(sorted.Count);
        foreach (var (kind, count) in sorted)
            list.Int(kind).Int(count);
        return list.ToArray();
    }
}
