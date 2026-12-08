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

    internal static bool PublicStaffMessage(Hierarchy rank, int channel)
        => channel == 0 && IsStaff(rank);
}
