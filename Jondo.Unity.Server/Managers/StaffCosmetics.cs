using Jondo.Shared;

namespace Jondo.Unity.Server.Managers;

/// <summary>Retirement filter for the two former selectable staff cosmetics.</summary>
internal static class StaffCosmetics
{
    internal static bool IsRetiredTitle(long title) => title == InfiniteStaffCosmetics.TitleId;
    internal static bool IsRetiredOrnament(long ornament) => ornament == InfiniteStaffCosmetics.OrnamentId;

    // Apply on reads as well as writes: historical wardrobe/outfit rows may still contain
    // these IDs until the separate reversible cleanup runs. No role can equip them again.
    internal static int VisibleTitle(int title) => IsRetiredTitle(title) ? Wardrobe.None : title;
    internal static int VisibleOrnament(int ornament) => IsRetiredOrnament(ornament) ? Wardrobe.None : ornament;
}
