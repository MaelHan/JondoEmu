using System.Net.Sockets;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;

namespace Jondo.Unity.Server.Handlers;

public static partial class CommandHandler
{
    private static async Task StaffFormAsync(NetworkStream stream, string rest, int channel)
    {
        var session = SessionContext.Current;
        var rank = StaffIdentity.RankOf(session.AccountId);
        var requested = StaffAppearance.Parse(FirstWord(rest, out var target).ToLowerInvariant());
        string name = target.Length == 0 ? session.State.CharacterName : target.TrimStart('@');
        if (requested == StaffForm.Eagle && !StaffAppearance.MayUse(rank, StaffForm.Eagle))
        {
            await NotifyAsync(stream, T("staffform.eagle_admin_only"), channel, 0);
            return;
        }
        if (requested is not StaffForm form || !StaffAppearance.MayUse(rank, form) || !session.IsInWorld || !session.HasCharacter ||
            !StaffAppearance.MayChange(rank, session.State.CharacterName, name, session.State.IsInFight))
        {
            await NotifyAsync(stream, T("staffform.refused"), channel, 0);
            return;
        }

        var character = DatabaseManager.GetCharacterById(session.CharacterId);
        if (character == null || character.AccountId != session.AccountId) return;
        if (form != StaffForm.Normal)
        {
            if (StaffAppearance.LookFor(rank, form) == null)
            {
                await NotifyAsync(stream, T("staffform.unavailable"), channel, 0);
                return;
            }
            if (Phantoms.Is(character.Id) || Mutations.OfCharacter(character.Id) != null ||
                SlotLooks.DisguiseLook(SlotLooks.Of(character.Id)) != null)
            {
                await NotifyAsync(stream, T("staffform.disguise"), channel, 0);
                return;
            }
        }

        session.State.StaffFormRank = form != StaffForm.Normal ? (int)rank : 0;
        session.State.StaffForm = form;
        await MapPresenceService.Live.RefreshAsync(session, character);
        await NotifyAsync(stream, T(form != StaffForm.Normal ? "staffform.on" : "staffform.off"), channel, 0);
    }
}
