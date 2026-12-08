using Jondo.Unity.Protocol.Game;

namespace Jondo.Unity.Server.Network;

/// <summary>Staff identity always derives from the authenticated account, never the incoming chat.</summary>
internal static class StaffIdentity
{
    internal static Hierarchy RankOf(long accountId) => Rank(DatabaseManager.GetAccountRole(accountId));

    internal static Hierarchy Rank(int role)
        => role is >= (int)Hierarchy.RolePlayer and <= (int)Hierarchy.RoleAdmin
            ? (Hierarchy)role : Hierarchy.RolePlayer;

    internal static bool IsStaff(Hierarchy rank)
        => rank is >= Hierarchy.RoleModerator and <= Hierarchy.RoleAdmin;

    // Display-only decoration; the stored name remains the character's identity.
    internal static string DisplayName(string name, Hierarchy rank)
        => IsStaff(rank) ? "[" + name.Trim('[', ']') + "]" : name;

    // Hidden native titles in the 3.6.10.11 TitlesDataRoot (category 11).
    // Admin has a native hierarchy label but no dedicated catalogue title.
    internal static int? TitleFor(Hierarchy rank) => rank switch
    {
        Hierarchy.RoleModerator => 215,
        Hierarchy.RoleGameMasterPadawan => 333,
        Hierarchy.RoleGameMaster => 334,
        _ => null
    };

    internal static bool PublicStaffMessage(Hierarchy rank, int channel)
        => channel == 0 && IsStaff(rank);
}
