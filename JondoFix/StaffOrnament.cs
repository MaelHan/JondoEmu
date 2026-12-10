using System;
using HarmonyLib;
using Il2CppCore.DataCenter;
using Il2CppCore.DataCenter.Metadata.Appearance;
using Il2CppCore.UILogic.Bindings;
using Il2CppCore.UILogic.Components.Tooltips.Builder;
using Il2CppCore.UILogic.Inventory.Uis.Cosmetic;
using Il2CppCysharp.Threading.Tasks;
using Jondo.Shared;
using MelonLoader;
using UnityEngine;
using UnityEngine.UIElements;

namespace JondoFix
{
    // The server owns entitlement and the equipped OrnamentId. This module only supplies
    // the local catalogue entry and graphics for that additional ID, without replacing natives.
    internal static class StaffOrnament
    {
        private const string SlotName = "JondoEquippedStaffOrnament";
        // Reused unchanged from the existing staff mark, sourced from the client ankama.png.
        private const string Mark = "iVBORw0KGgoAAAANSUhEUgAAACQAAAAkCAYAAADhAJiYAAAEWklEQVR4nO2Y22scVRzHP+fMzm6y2Ww2JCbFG9qSQqPQPmjBy0tiUVCqEG1EKL6ItPRBfRAC4kv9AxqLPgiC+FD7EMFig6KiFrGtiD5FaGramthik7S5bLObzbqXGTlnZ7I7s7OT7ZMr+IPh7JnzOyff3/d3OxNhmqZNC4mkxUTSYiJpMZG0mEhaTCK1k32xJNujMWyhoNoIBdd5hLRBuL8r63pNuHP3sTffCQMKlsXklSwL6+XbB3Sws4fHE50QsREREBFba9SO6r27jrG1niVtLqYLLKxv3D6gvLQCwfyQzbBYKmIYQoNwmVAMKCZsCfGYYOieOMmI9IDOWxYlu1LqIhKefaCDqCn0vrNX8lxbLTUGpN0RYPH712/y61q4hV1Ryed9d9OVjFUZVKNVcauSNlMw/nwvHXGh11//dIkTP2UbA9IWB9AvhXNiiGiNWne6o+XEnvsHo2yuR836c3yAgmNBbI2noqMNqoLR55Sr+y0Lflv4m4TD0MJafaB7XeZjSDiH11oYCsrwgVHnUd2fK9qMfriIEAIpYHXd2gpQg2wSTfRfEQBGzVUJqDFobUOd1fi8gKCuT+2ibbO3p52XdnTpeTQi+PJali/mstzfZTJ3q7jJkAdMBCKGTcGyua83wlv7UxRtq5KlBkgDLvxV4L3JbFhQ19eZMjCYijI6kNQ7Jq+ucW4+x+E9KUZ2JTjw2XXKyjOGF4w65/JikT+Xi+zoNznwSLwuRr+dkuGAAoueQFfvsrR5d2qZjy6kObQnxWt7u5nNFqoO8IE5N7fB2KkVMvmK64ISRlXy0BgKrMACSti8/csNTvx+i/HhPl58MOlU4lqDqmBOTWU59MkSh4c7SW9YXJwv1ieM0lckeKPGNwtoB7GI4PRsholLaxwbqoLRespNTlAbpmLR4tiZNG9MLHPkiSRHX0jpyqy1/GD0GBLUUb2hvjgibAwpOL6vj2d2JuqySTdTldZli3e+WuXj8xmOjnTzyrDSrWm4fjBqHgbo/GqOFbuke5Pbs0wT5tdLPLStjacHOupT27BRLS6dt3j15E3+WCoxvKuNroTg5M9ZDANm5ktEHGM9YNQ7BbYRoA8ur9BIBu+IUZQV93lS22FI9U8FRsn303n91Mpjg9F6MC7DDWMoRGwRUPTcSt6MaJf5wDiMbQnoqXs72L894T1PNABjNInHX8kbMORNe2B0oJPxoX7yWLT/KJiYzlSh+8C4MdEMR0on8DIXxtDOVJQ3H+5BmtDRLjm4uxPT1VAM+WLAHZsBpK9FQTdLGcLQTLrA2NkbHH+yj0yuzNh3SxSt4Bhwx7t6DcZf7iZXshCGqFjs3igdVi1s7uyXwdfcrVx25mqOI18vspIvM32z4ImBaFt9YCbbJCOPVntUYGqH3LnjCe/dRjT7bb8tafDc7jixmFMFna8OHawhXyG6zrhz4Z2rbj8zW+L0NzWG///Phv/al6ukxUTSYiJpMZH/NgC//APoi7TdIzX/gwAAAABJRU5ErkJggg==";
        private static Texture2D _mark;

        internal static bool IsSelected(CharacterTooltipBuilder builder)
            => JondoFixMod.UseLocalRedirect && builder != null &&
               builder.m_tooltipInfo != null &&
               builder.m_tooltipInfo.ornamentAssetId == InfiniteStaffCosmetics.OrnamentId;

        internal static Texture2D Texture
        {
            get
            {
                if (_mark != null) return _mark;
                var image = new Texture2D(36, 36, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(image, Convert.FromBase64String(Mark), true))
                {
                    UnityEngine.Object.Destroy(image);
                    throw new InvalidOperationException("Staff ornament image could not be decoded");
                }
                _mark = image;
                return _mark;
            }
        }

        internal static void Clear(CharacterTooltipBuilder builder)
        {
            var root = builder?.root;
            if (root != null) UQueryExtensions.Q(root, SlotName, (string)null)?.RemoveFromHierarchy();
        }

        internal static void Draw(CharacterTooltipBuilder builder)
        {
            if (!IsSelected(builder)) return;
            var texts = UQueryExtensions.Q(builder.root, "ctr_texts", (string)null);
            if (texts == null) return;
            var logo = new VisualElement { name = SlotName, pickingMode = PickingMode.Ignore };
            logo.style.backgroundImage = new StyleBackground(Texture);
            logo.style.width = new StyleLength(36f);
            logo.style.height = new StyleLength(36f);
            logo.style.alignSelf = new StyleEnum<Align>(Align.Center);
            logo.style.marginBottom = new StyleLength(4f);
            texts.Insert(0, logo);
        }
    }

    [HarmonyPatch(typeof(DataCenterModule), "get_ornamentsDataRoot")]
    internal static class StaffOrnamentCatalogue
    {
        private static void Postfix(OrnamentsDataRoot __result)
        {
            if (!JondoFixMod.UseLocalRedirect || __result?.objectsById == null) return;
            try
            {
                long id = InfiniteStaffCosmetics.OrnamentId;
                if (!__result.objectsById.ContainsKey(id))
                {
                    __result.objectsById.Add(id, new OrnamentData
                    {
                        id = InfiniteStaffCosmetics.OrnamentId,
                        nameId = 0,
                        assetId = InfiniteStaffCosmetics.OrnamentId,
                        iconId = InfiniteStaffCosmetics.OrnamentId,
                        order = 0,
                        m_name = InfiniteStaffCosmetics.TitleName
                    });
                }
                // All viewers need the definition to render equipped staff. Only eligible
                // local accounts see it in their collection; ownership comes from the server.
                __result.objectsById[id].visible = InfiniteStaffCosmetics.VisibleInLocalCollection();
            }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament catalogue: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(OrnamentData), "get_name")]
    internal static class StaffOrnamentName
    {
        private static bool Prefix(OrnamentData __instance, ref string __result)
        {
            if (!JondoFixMod.UseLocalRedirect || __instance == null ||
                __instance.id != InfiniteStaffCosmetics.OrnamentId) return true;
            __result = InfiniteStaffCosmetics.TitleName;
            return false;
        }
    }

    [HarmonyPatch(typeof(CosmeticOrnamentsTab), nameof(CosmeticOrnamentsTab.LoadAndApplyOrnament))]
    internal static class StaffOrnamentThumbnail
    {
        private static bool Prefix(int __0, CosmeticOrnamentBinding __1, ref UniTaskVoid __result)
        {
            if (!JondoFixMod.UseLocalRedirect || __0 != InfiniteStaffCosmetics.OrnamentId) return true;
            try
            {
                if (__1?.ornamentIcon != null)
                    __1.ornamentIcon.style.backgroundImage = new StyleBackground(StaffOrnament.Texture);
            }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament thumbnail: " + ex.Message); }
            __result = default;
            return false;
        }
    }

    [HarmonyPatch(typeof(CharacterTooltipBuilder), nameof(CharacterTooltipBuilder.ShowAlignmentOrOrnament))]
    internal static class StaffOrnamentNativeLoad
    {
        // Its graphics are supplied above the name after the standard tooltip is populated.
        // Do not request a nonexistent client asset for our ID; all native IDs keep their loader.
        private static bool Prefix(CharacterTooltipBuilder __instance) => !StaffOrnament.IsSelected(__instance);
    }

    [HarmonyPatch(typeof(CharacterTooltipBuilder), nameof(CharacterTooltipBuilder.SetupViewWithContent))]
    internal static class StaffOrnamentTooltip
    {
        // Tooltip builders are reused. Removing the previous element also handles unequip (0)
        // and switching back to any ordinary ornament, with no identity API or forced badge.
        private static void Prefix(CharacterTooltipBuilder __instance) => StaffOrnament.Clear(__instance);
        private static void Postfix(CharacterTooltipBuilder __instance)
        {
            try { StaffOrnament.Draw(__instance); }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament tooltip: " + ex.Message); }
        }
    }
}
