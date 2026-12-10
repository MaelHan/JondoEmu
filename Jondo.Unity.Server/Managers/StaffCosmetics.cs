using Jondo.Shared;
using Jondo.Unity.Launcher;
using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Server.Network;

namespace Jondo.Unity.Server.Managers;

/// <summary>Role-gated native cosmetics. Collection entitlement never changes a staff rank.</summary>
internal static class StaffCosmetics
{
    internal static bool MayUse(int role) => role is Roles.Moderador or Roles.Administrador;

    internal static int RoleOfCharacter(long characterId)
    {
        var character = DatabaseManager.GetCharacterById(characterId);
        return character == null ? Roles.Jugador : DatabaseManager.GetAccountRole(character.AccountId);
    }

    internal static bool MayChooseTitle(int title, int role)
        => title == InfiniteStaffCosmetics.TitleId
            ? MayUse(role) && !Titles.All.Contains((long)InfiniteStaffCosmetics.TitleId)
            : Titles.HasTitle(title);

    internal static bool MayChooseOrnament(int ornament, int role)
        => ornament == InfiniteStaffCosmetics.OrnamentId
            ? MayUse(role) && !Titles.AllOrnaments.Contains((long)InfiniteStaffCosmetics.OrnamentId)
            : Titles.HasOrnament(ornament);

    internal static (IReadOnlyList<long> Titles, IReadOnlyList<long> Ornaments) Offered(long characterId, int role)
    {
        // Keep the native catalogues unchanged; these two additions are per authenticated owner.
        var titles = Titles.All.ToList();
        var ornaments = Titles.AllOrnaments.ToList();
        if (MayChooseTitle(InfiniteStaffCosmetics.TitleId, role))
        {
            Titles.Grant(characterId, [InfiniteStaffCosmetics.TitleId]);
            titles.Add(InfiniteStaffCosmetics.TitleId);
        }
        if (MayChooseOrnament(InfiniteStaffCosmetics.OrnamentId, role))
            ornaments.Add(InfiniteStaffCosmetics.OrnamentId);
        return (titles, ornaments);
    }

    internal static int VisibleTitle(int title, int role)
        => title == InfiniteStaffCosmetics.TitleId && !MayUse(role) ? Wardrobe.None : title;

    internal static int VisibleOrnament(int ornament, int role)
        => ornament == InfiniteStaffCosmetics.OrnamentId && !MayUse(role) ? Wardrobe.None : ornament;

    internal static int MapTitle(int equipped, Hierarchy rank)
    {
        int title = VisibleTitle(equipped, (int)rank);
        // An explicitly equipped custom title wins over the old forced moderator title.
        // On removal, the custom text disappears; the native staff identity stays intact.
        return title == InfiniteStaffCosmetics.TitleId ? title : StaffIdentity.TitleFor(rank) ?? title;
    }
}
