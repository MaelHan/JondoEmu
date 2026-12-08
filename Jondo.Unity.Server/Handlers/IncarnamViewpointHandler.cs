using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Protocol;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;

namespace Jondo.Unity.Server.Handlers
{
    internal static class IncarnamViewpointHandler
    {
        internal static async Task<bool> TryAsync(GameSession session, long map, int element, int skillInstance)
        {
            var scope = IncarnamViewpoints.For(map, element);
            if (scope == null) return false;

            // Do not let an invalid choice fall back to a generic quest click.
            if (GameState.IsInFight || skillInstance == 0 ||
                !InteractiveRegistry.TryResolveUse(map, element, skillInstance, out _, out var action) ||
                action.Kind != InteractiveActionKind.DocumentView)
                return true;

            var view = scope.Views.FirstOrDefault(v => v.Skill == action.SkillId);
            if (view == null) return true;

            if (SessionContext.State.ElementsUsed.Add(element))
                DatabaseManager.RememberElement(GameState.CharacterId, element);

            await session.SendAsync(InteractiveUseMessages.Started(session, element, action.SkillId));

            // The same ordinary objective and prerequisites as a normal click.
            // Looking through a telescope is also available without that quest.
            await Quests.OnInteractiveUsedAsync(session, map, element, skillInstance);
            await ReadingItemHandler.OpenAsync(session, view.Document);
            return true;
        }
    }
}
