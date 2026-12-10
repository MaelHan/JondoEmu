using HarmonyLib;
using Il2CppCore.UILogic.Components;
using Il2CppCore.UILogic.Components.Tooltips.Builder;
using Jondo.Shared;
using UnityEngine;
using UnityEngine.UIElements;

namespace JondoFix
{
    // The title and ornament now follow native equipment. Never add permanent branding,
    // override the native title text or request staff identity over HTTP.
    [HarmonyPatch(typeof(CharacterTooltipBuilder), nameof(CharacterTooltipBuilder.SetupViewWithContent))]
    public static class StaffBadge
    {
        public static void Tick() { }

        private static void Postfix(CharacterTooltipBuilder __instance)
        {
            if (!JondoFixMod.UseLocalRedirect || __instance == null) return;
            var root = __instance.root;
            if (root == null) return;
            UQueryExtensions.Q(root, "JondoLocalStaffBadge", (string)null)?.RemoveFromHierarchy();
            var title = UQueryExtensions.Q(root, "lbl_title", (string)null)?.TryCast<DofusLabel>();
            if (title != null && title.text == InfiniteStaffCosmetics.TitleName)
                title.style.color = new StyleColor(new Color(0.25f, 0.8f, 0.45f, 1f));
        }
    }
}
