using System;
using System.IO;
using System.Collections.Generic;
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
/// An explicitly selected player may also play their own controlled summons.
/// Ordinary clients, mixed groups and PvP retain their normal clocks.
/// </summary>
internal static class NativeQaCombatClock
{
    internal const int TurnDeciseconds = 1200;
    private static readonly (long Account, long Character) Selected =
        Read(Path.Combine(Paths.Root, "config", "native_qa_combat.json"));
    private static readonly (long Account, long Character)[] Group =
        ReadGroup(Path.Combine(Paths.Root, "config", "native_qa_combat.json"), Selected);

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

    /// <summary>Optional additional QA participants. All must fight alongside the primary
    /// selected character; there cannot be two eligible fights competing for the turn ticket.</summary>
    internal static (long Account, long Character)[] ReadGroup(string path, (long Account, long Character) primary)
    {
        if (primary.Account <= 0 || primary.Character <= 0) return [];
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (!document.RootElement.TryGetProperty("groupMembers", out var list)
                || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() is < 1 or > 7)
                return [];
            var result = new List<(long Account, long Character)> { primary };
            foreach (var entry in list.EnumerateArray())
            {
                if (!entry.GetProperty("accountId").TryGetInt64(out long account) || account <= 0
                    || !entry.GetProperty("characterId").TryGetInt64(out long character) || character <= 0
                    || result.Any(p => p.Account == account || p.Character == character))
                    return [];
                result.Add((account, character));
            }
            return result.ToArray();
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (JsonException) { }
        catch (InvalidOperationException) { }
        catch (KeyNotFoundException) { }
        return [];
    }

    private static readonly (long Account, long Character)[] IndependentSolos = ReadIndependentSolos(
        Path.Combine(Paths.Root, "config", "native_qa_combat.json"), Group.Prepend(Selected));

    internal static (long Account, long Character)[] ReadIndependentSolos(
        string path, IEnumerable<(long Account, long Character)> existing)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (!document.RootElement.TryGetProperty("independentSoloCharacters", out var list)
                || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() > 16)
                return [];

            var usedAccounts = existing.Select(player => player.Account).ToHashSet();
            var usedCharacters = existing.Select(player => player.Character).ToHashSet();
            var result = new List<(long Account, long Character)>();
            foreach (var entry in list.EnumerateArray())
            {
                if (!entry.GetProperty("accountId").TryGetInt64(out long account) || account <= 0
                    || !entry.GetProperty("characterId").TryGetInt64(out long character) || character <= 0
                    || !usedAccounts.Add(account) || !usedCharacters.Add(character))
                    return [];
                result.Add((account, character));
            }
            return result.ToArray();
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (JsonException) { }
        catch (InvalidOperationException) { }
        catch (KeyNotFoundException) { }
        return [];
    }

    internal static bool Enabled(FightInstance fight, Fighter? fighter, GameSession? session)
        => TryTicketSlot(fight, fighter, session, out _);

    private static bool TryTicketSlot(FightInstance fight, Fighter? fighter, GameSession? session, out long slot)
    {
        slot = 0;
        if (session == null) return false;
        var controller = ControlledQaPlayer(fight, fighter, session.CharacterId);
        if (controller == null) return false;
        long account = session.AccountId;
        long character = session.CharacterId;
        string address = session.State.ClientIp;
        if (Eligible(Selected, fight, controller, account, character, address)
            || EligibleGroup(Group, fight, controller, account, character, address,
                id => SessionRegistry.FindByCharacter(id) is { } member
                    ? (member.AccountId, member.CharacterId, member.State.ClientIp) : null))
            return true;
        if (!IndependentSolos.Any(selected => Eligible(selected, fight, controller, account, character, address)))
            return false;
        slot = account;
        return true;
    }

    /// <summary>Only a real participant or a directly owned, actively controlled summon
    /// may use the selected player's existing local QA eligibility. Enemy, autonomous,
    /// foreign and detached actors are excluded. This does not change their ownership.</summary>
    internal static Fighter? ControlledQaPlayer(FightInstance fight, Fighter? actor, long character)
    {
        if (character <= 0 || actor == null || !actor.IsAlive
            || !ReferenceEquals(fight.Buscar(actor.Id), actor)) return null;
        var owner = fight.Buscar(character);
        if (owner == null || owner.IsMonster || owner.EsInvocado || owner.IsBot || !owner.IsAlive)
            return null;
        if (ReferenceEquals(actor, owner)) return owner;
        return actor.EsInvocado && actor.Invocador == owner.Id
            && actor.TeamId == owner.TeamId && !actor.PlaysOnItsOwn
            && actor.ControlledBy(character) ? owner : null;
    }

    internal static bool EligibleGroup((long Account, long Character)[] selected, FightInstance fight,
        Fighter? fighter, long accountId, long characterId, string clientIp,
        Func<long, (long Account, long Character, string Ip)?> resolve)
    {
        if (selected.Length < 2 || selected.Length > 8 || fighter == null || fighter.Id != characterId
            || fighter.IsMonster || fighter.EsInvocado || fighter.IsBot
            || fight.Reglas != FightRules.ContraMonstruos || !Local(clientIp)
            || !selected.Contains((accountId, characterId)))
            return false;
        var humans = fight.Azul.Concat(fight.Rojo).Where(f => !f.IsMonster && !f.EsInvocado).ToArray();
        if (humans.Length != selected.Length || humans.Any(h => h.IsBot || h.TeamId != fighter.TeamId))
            return false;
        foreach (var participant in humans)
        {
            var member = resolve(participant.Id);
            if (member is not { } identity || identity.Character != participant.Id || !Local(identity.Ip)
                || !selected.Contains((identity.Account, identity.Character)))
                return false;
        }
        return selected.All(pair => humans.Count(h => h.Id == pair.Character) == 1);
    }

    private static bool Local(string clientIp)
    {
        if (!IPAddress.TryParse(clientIp, out var ip)) return false;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        return IPAddress.IsLoopback(ip);
    }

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
    private static readonly Dictionary<long, QaTurnIntent.Ticket> CurrentTickets = new();

    // Called only by the actual combat turn announcement, never by a client request.
    internal static void PublishTurn(FightInstance fight, Fighter fighter, GameSession? session)
    {
        lock (TurnLock)
        {
            bool enabled = TryTicketSlot(fight, fighter, session, out long slot);
            try
            {
                // Starting an enemy turn only invalidates tickets from this fight.
                foreach (long previous in CurrentTickets.Where(item => item.Value.Fight == fight.FightId)
                             .Select(item => item.Key).ToArray())
                    DiscardTicket(previous);

                if (!enabled) return;
                DiscardTicket(slot);
                var ticket = new QaTurnIntent.Ticket(Guid.NewGuid().ToString("N"), fight.FightId,
                    fight.RoundNumber, fight.TurnSlot, fighter.Id, session!.AccountId);
                string directory = QaTurnIntent.DirectoryForRoot(Paths.Root, slot);
                QaTurnIntent.Write(QaTurnIntent.TicketPath(directory), ticket);
                CurrentTickets[slot] = ticket;
            }
            catch (Exception ex) { Program.LogDebug("[NativeQA] Turn ticket unavailable: " + ex.Message); }
        }
    }

    private static void DiscardTicket(long slot)
    {
        CurrentTickets.Remove(slot);
        string directory = QaTurnIntent.DirectoryForRoot(Paths.Root, slot);
        QaTurnIntent.Remove(QaTurnIntent.IntentPath(directory));
        QaTurnIntent.Remove(QaTurnIntent.TicketPath(directory));
    }

    internal static bool AcceptPass(FightInstance fight, Fighter fighter, GameSession session,
        bool isAfk, bool harness)
    {
        if (!TryTicketSlot(fight, fighter, session, out long slot))
            return ShouldAccept(isAfk, harness, false, false);
        lock (TurnLock)
        {
            if (!CurrentTickets.TryGetValue(slot, out var ticket) || ticket.Fight != fight.FightId
                || ticket.Round != fight.RoundNumber || ticket.Slot != fight.TurnSlot
                || ticket.Character != fighter.Id || ticket.Account != session.AccountId)
                return !isAfk;
            bool intent = false;
            try
            {
                string directory = QaTurnIntent.DirectoryForRoot(Paths.Root, slot);
                intent = QaTurnIntent.Consume(directory, ticket, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    allowLegacyAccount: slot == 0);
                if (!isAfk || intent)
                    DiscardTicket(slot);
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
