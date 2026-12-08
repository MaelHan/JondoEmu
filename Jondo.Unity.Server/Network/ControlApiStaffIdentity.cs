using System.Text.Json;

namespace Jondo.Unity.Server.Network;

public static partial class ControlApi
{
    // Public, visible character identity only; the requester must have a session in the world.
    // The rank is obtained from the authenticated account, never from a cosmetic or name.
    private static Respuesta StaffIdentityForTooltip(string body, long viewerAccount)
    {
        var viewer = InTheWorld(viewerAccount);
        if (viewer == null) return Mal(409, "world");
        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("name", out var value) || value.ValueKind != JsonValueKind.String)
            return Mal(400, "name");
        string name = value.GetString() ?? "";
        if (name.Length > 64 || !name.StartsWith("[") || !name.EndsWith("]")) return Bien(new { role = 0 });
        var target = SessionRegistry.FindByName(name);
        if (target == null || !target.IsInWorld || !target.Map.SameInstance(viewer.Map))
            return Bien(new { role = 0 });
        var rank = StaffIdentity.RankOf(target.AccountId);
        if (!StaffIdentity.IsStaff(rank) || !string.Equals(
            StaffIdentity.DisplayName(target.State.CharacterName, rank), name, StringComparison.Ordinal))
            return Bien(new { role = 0 });
        return Bien(new { role = (int)rank });
    }
}
