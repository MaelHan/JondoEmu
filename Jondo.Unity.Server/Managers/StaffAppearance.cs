using Jondo.Unity.Launcher;
using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Server.Network;
using System.Text.Json;

namespace Jondo.Unity.Server.Managers;

/// <summary>Temporary, roleplay-only, server-authorized staff appearance. No inventory or stats changes.</summary>
internal static class StaffAppearance
{
    // Native 3.6.10.11 NPC 7816, verified from the shipped catalogue and bones.
    internal const string ModeratorLion = "{9530||1=#DA8437,2=#AC3427,3=#7F7F7F,4=#7F7F7F,5=#7F7F7F,6=#D8A439|115}";

    internal static string? LookFor(Hierarchy rank)
    {
        if (rank == Hierarchy.RoleModerator) return ModeratorLion;
        if (rank != Hierarchy.RoleAdmin) return null;
        // Never guess a legacy bone: the old eagle bone 1150 is absent from the Unity client.
        // An operator may supply a verified native eagle look through the server config only.
        string file = Path.Combine(Paths.Root, "config", "staff_appearance.json");
        try
        {
            if (!File.Exists(file)) return null;
            using var json = JsonDocument.Parse(File.ReadAllText(file));
            if (!json.RootElement.TryGetProperty("administratorEagleLook", out var value)) return null;
            string? look = value.GetString();
            if (string.IsNullOrWhiteSpace(look)) return null;
            var parsed = Npcs.Variantes(look);
            if (parsed.Count != 1 || parsed[0].Bones <= 0) return null;
            string asset = Path.Combine(Paths.ClientContentDir, "Characters", "Bones",
                $"bones_assets_bone_{parsed[0].Bones}.bundle");
            return File.Exists(asset) ? look : null;
        }
        catch (Exception ex) { Program.LogDebug($"[Staff appearance] {ex.Message}"); return null; }
    }

    internal static bool MayChange(Hierarchy rank, string ownName, string requestedName, bool inFight)
        => IsFormRank(rank) && !inFight &&
           (string.Equals(ownName, requestedName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(StaffIdentity.DisplayName(ownName, rank), requestedName, StringComparison.OrdinalIgnoreCase));

    internal static bool IsFormRank(Hierarchy rank)
        => rank is Hierarchy.RoleModerator or Hierarchy.RoleAdmin;

    internal static EntityLook? ActiveLook(DbCharacter character)
    {
        var current = SessionContext.Actual;
        var session = current?.CharacterId == character.Id ? current : SessionRegistry.FindByCharacter(character.Id);
        if (session == null || session.AccountId != character.AccountId) return null;
        var rank = StaffIdentity.RankOf(session.AccountId);
        if (session.State.StaffFormRank != (int)rank || !IsFormRank(rank)) return null;
        string? look = LookFor(rank);
        return look == null ? null : MonsterMessages.Look(look, false);
    }
}
