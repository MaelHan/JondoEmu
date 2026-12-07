using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using Jondo.Unity.Launcher;
using Jondo.Unity.World.Fights;

namespace Jondo.Unity.Server.Network;

/// <summary>
/// Explicit local-only opt-in for the native background-client QA harness.
/// No test API, account creation, reward, damage, or quest-state privileges.
/// Ordinary clients, group fights and PvP retain their normal clocks.
/// </summary>
internal static class NativeQaCombatClock
{
    internal const int TurnDeciseconds = 1200;
    private static readonly (long Account, long Character) Selected =
        Read(Path.Combine(Paths.Root, "config", "native_qa_combat.json"));

    internal static (long Account, long Character) Read(string path)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;
            if (root.GetProperty("accountId").TryGetInt64(out long account) &&
                root.GetProperty("characterId").TryGetInt64(out long character) &&
                account > 0 && character > 0)
                return (account, character);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (JsonException) { }
        catch (InvalidOperationException) { }
        catch (System.Collections.Generic.KeyNotFoundException) { }
        return default; // fail closed
    }

    internal static bool Enabled(FightInstance fight, Fighter? fighter, GameSession? session)
        => session != null && Eligible(Selected, fight, fighter, session.AccountId,
                                      session.CharacterId, session.State.ClientIp);

    internal static bool Eligible((long Account, long Character) selected, FightInstance fight,
        Fighter? fighter, long accountId, long characterId, string clientIp)
    {
        if (selected.Account <= 0 || selected.Character <= 0 ||
            accountId != selected.Account || characterId != selected.Character ||
            fighter == null || fighter.Id != characterId ||
            fighter.IsMonster || fighter.EsInvocado || fighter.IsBot ||
            fight.Reglas != FightRules.ContraMonstruos ||
            !IPAddress.TryParse(clientIp, out var ip))
            return false;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (!IPAddress.IsLoopback(ip)) return false;

        // Include dead participants: another player must not gain this policy
        // merely because they have fallen. NPC allies and summons do not count.
        var humans = fight.Azul.Concat(fight.Rojo)
            .Where(f => !f.IsMonster && !f.EsInvocado).ToArray();
        return humans.Length == 1 && humans[0].Id == characterId;
    }

    internal static int Duration(FightInstance fight, Fighter fighter, GameSession? session, int ordinary)
        => Enabled(fight, fighter, session) ? Math.Max(ordinary, TurnDeciseconds) : ordinary;
}
