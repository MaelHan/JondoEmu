using System;
using System.IO;
using System.Net;
using Jondo.Unity.Launcher;

namespace Jondo.Unity.Server.Network;

/// <summary>Local QA only: shorten the waiting period, not the actual harvesting,
/// combat, random quantities, inventory delivery or quest criteria. A separate
/// explicit config file is required. No remotely callable QA action.</summary>
internal static class NativeQaHarvestClock
{
    private static readonly (long Account, long Character) Selected =
        NativeQaCombatClock.Read(Path.Combine(Paths.Root, "config", "native_qa_harvest.json"));

    internal static TimeSpan Duration(int minutes, GameSession session) =>
        Duration(minutes, Selected, session.AccountId, session.CharacterId, session.State.ClientIp);

    internal static TimeSpan Duration(int minutes, (long Account, long Character) selected,
        long account, long character, string ipText)
    {
        if (selected.Account > 0 && selected.Character > 0 &&
            selected.Account == account && selected.Character == character &&
            IPAddress.TryParse(ipText, out var ip))
        {
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
            if (IPAddress.IsLoopback(ip)) return TimeSpan.FromSeconds(2);
        }
        return TimeSpan.FromMinutes(minutes);
    }
}
