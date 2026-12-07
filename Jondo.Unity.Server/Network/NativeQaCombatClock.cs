using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using Jondo.Unity.Launcher;
using JondoFix;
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

    private static readonly object TurnLock = new();
    private static QaTurnIntent.Ticket? CurrentTicket;

    // Called only by the actual combat turn announcement, never by a client request.
    internal static void PublishTurn(FightInstance fight, Fighter fighter, GameSession? session)
    {
        lock (TurnLock)
        {
            bool enabled = Enabled(fight, fighter, session);
            if (!enabled && CurrentTicket?.Fight != fight.FightId) return;
            CurrentTicket = null;
            try
            {
                string dir = QaTurnIntent.DirectoryForRoot(Paths.Root);
                QaTurnIntent.Remove(QaTurnIntent.IntentPath(dir));
                QaTurnIntent.Remove(QaTurnIntent.TicketPath(dir));
                if (!enabled) return;
                var ticket = new QaTurnIntent.Ticket(Guid.NewGuid().ToString("N"), fight.FightId,
                    fight.RoundNumber, fight.TurnSlot, fighter.Id);
                QaTurnIntent.Write(QaTurnIntent.TicketPath(dir), ticket);
                CurrentTicket = ticket;
            }
            catch (Exception ex) { Program.LogDebug("[NativeQA] Turn ticket unavailable: " + ex.Message); }
        }
    }

    internal static bool AcceptPass(FightInstance fight, Fighter fighter, GameSession session,
        bool isAfk, bool harness)
    {
        bool eligible = Enabled(fight, fighter, session);
        if (!eligible) return ShouldAccept(isAfk, harness, false, false);
        lock (TurnLock)
        {
            var ticket = CurrentTicket;
            bool same = ticket != null && ticket.Fight == fight.FightId && ticket.Round == fight.RoundNumber
                && ticket.Slot == fight.TurnSlot && ticket.Character == fighter.Id;
            if (!same) return !isAfk;
            bool intent = false;
            try
            {
                string dir = QaTurnIntent.DirectoryForRoot(Paths.Root);
                intent = QaTurnIntent.Consume(dir, ticket!, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                if (!isAfk || intent)
                {
                    CurrentTicket = null;
                    QaTurnIntent.Remove(QaTurnIntent.TicketPath(dir));
                }
            }
            catch (Exception ex) { Program.LogDebug("[NativeQA] Turn intent unavailable: " + ex.Message); }
            if (isAfk && intent)
                Program.LogDebug($"[NativeQA] Explicit native End Turn accepted for fight {fight.FightId}, round {fight.RoundNumber}, slot {fight.TurnSlot}.");
            return ShouldAccept(isAfk, harness, true, intent);
        }
    }

    internal static bool ShouldAccept(bool isAfk, bool harness, bool eligible, bool explicitIntent)
        => !isAfk || (eligible ? explicitIntent : !harness);

    internal static int Duration(FightInstance fight, Fighter fighter, GameSession? session, int ordinary)
        => Enabled(fight, fighter, session) ? Math.Max(ordinary, TurnDeciseconds) : ordinary;
}
