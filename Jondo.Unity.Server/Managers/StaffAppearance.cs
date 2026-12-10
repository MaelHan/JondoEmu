using Jondo.Unity.Launcher;
using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Server.Network;
using System.Text.Json;

namespace Jondo.Unity.Server.Managers;

/// <summary>Temporary, roleplay-only, server-authorized staff appearance. No inventory or stats changes.</summary>
internal enum StaffForm { Normal, Lion, Eagle }

internal static class StaffAppearance
{
    // Native 3.6.10.11 NPC 7816, verified from the shipped catalogue and bones.
    internal const string ModeratorLion = "{9530||1=#DA8437,2=#AC3427,3=#7F7F7F,4=#7F7F7F,5=#7F7F7F,6=#D8A439|115}";

    // Native NPC 4360, Maestro Anemo / Maitre Anemo, verified from the 3.6.10.11
    // NPC catalogue, shipped bone 705, rendered portrait and live admin transformation.
    internal const string AdministratorEagle = "{705||0=7274551}";

    internal static bool MayUse(Hierarchy rank, StaffForm form) => form switch
    {
        StaffForm.Normal or StaffForm.Lion => IsFormRank(rank),
        StaffForm.Eagle => rank == Hierarchy.RoleAdmin,
        _ => false
    };

    internal static StaffForm? Parse(string mode) => mode switch
    {
        "on" or "lion" => StaffForm.Lion, // Backwards compatible, and available for either rank.
        "eagle" or "aigle" => StaffForm.Eagle,
        "off" or "normal" => StaffForm.Normal,
        _ => null
    };

    internal static string? LookFor(Hierarchy rank, StaffForm form,
        string? configurationFile = null, string? clientContentDirectory = null)
    {
        if (!MayUse(rank, form)) return null;
        if (form == StaffForm.Lion) return ModeratorLion;
        if (form != StaffForm.Eagle) return null;
        // Use the verified native NPC appearance by default. Operators may override the look
        // for another supported client version; an explicit invalid override fails closed.
        string file = configurationFile ?? Path.Combine(Paths.Root, "config", "staff_appearance.json");
        try
        {
            string? look = AdministratorEagle;
            if (File.Exists(file))
            {
                using var json = JsonDocument.Parse(File.ReadAllText(file));
                if (json.RootElement.TryGetProperty("administratorEagleLook", out var value))
                    look = value.GetString();
            }
            if (string.IsNullOrWhiteSpace(look)) return null;
            var parsed = Npcs.Variantes(look);
            if (parsed.Count != 1 || parsed[0].Bones <= 0) return null;
            // This canonical look is already verified for the supported client. A headless
            // server need not install the client's graphics; custom overrides still require them.
            if (string.Equals(look, AdministratorEagle, StringComparison.Ordinal)) return look;
            string asset = Path.Combine(clientContentDirectory ?? Paths.ClientContentDir, "Characters", "Bones",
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
        if (session.State.StaffFormRank != (int)rank || !MayUse(rank, session.State.StaffForm)) return null;
        string? look = LookFor(rank, session.State.StaffForm);
        return look == null ? null : MonsterMessages.Look(look, false);
    }
}
