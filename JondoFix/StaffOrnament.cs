using System;
using HarmonyLib;
using Il2CppCore.DataCenter;
using Il2CppCore.DataCenter.Metadata.Appearance;
using Il2CppCore.UILogic.Bindings;
using Il2CppCore.UILogic.Components.Slots;
using Il2CppCore.UILogic.Components.Tooltips.Builder;
using Il2CppCore.UILogic.Inventory.Uis.Cosmetic;
using Il2CppCore.UILogic.Inventory.Uis.PlayerInventory;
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
        private const string IconName = "JondoStaffOrnamentIcon";
        private const string HiddenTitleClass = "jondo-staff-title-in-ornament";
        private static bool _thumbnailTraced, _bindingTraced, _slotTraced;
        private static bool _loadTraced;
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
            if (root == null) return;
            UQueryExtensions.Q(root, SlotName, (string)null)?.RemoveFromHierarchy();
            var title = UQueryExtensions.Q(root, "lbl_title", (string)null);
            if (title != null && title.ClassListContains(HiddenTitleClass))
            {
                title.RemoveFromClassList(HiddenTitleClass);
                // This runs before the native builder repopulates the tooltip, so its usual
                // visibility rules take over again for an ordinary title or ornament removal.
                title.style.display = new StyleEnum<DisplayStyle>(StyleKeyword.Null);
            }
        }

        internal static void Draw(CharacterTooltipBuilder builder)
        {
            if (!IsSelected(builder)) return;
            var texts = UQueryExtensions.Q(builder.root, "ctr_texts", (string)null);
            if (texts == null) return;
            var row = new VisualElement { name = SlotName, pickingMode = PickingMode.Ignore };
            row.style.flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row);
            row.style.alignItems = new StyleEnum<Align>(Align.Center);
            row.style.alignSelf = new StyleEnum<Align>(Align.Center);
            row.style.marginBottom = new StyleLength(4f);
            var logo = new Image { image = Texture, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            logo.style.width = new StyleLength(36f);
            logo.style.height = new StyleLength(36f);
            logo.style.flexShrink = new StyleFloat(0f);
            row.Add(logo);
            // titleName comes from the actual native equipped title, using the reserved
            // localization key for TitleId60000. Never infer it from account role or name.
            if (builder.m_tooltipInfo.titleName == InfiniteStaffCosmetics.TitleName)
            {
                var nativeTitle = UQueryExtensions.Q(builder.root, "lbl_title", (string)null);
                var title = new Label(InfiniteStaffCosmetics.TitleName)
                {
                    name = "JondoEquippedStaffTitle", pickingMode = PickingMode.Ignore
                };
                title.style.color = new StyleColor(new Color(0.25f, 0.8f, 0.45f, 1f));
                title.style.marginLeft = new StyleLength(6f);
                if (nativeTitle != null)
                {
                    title.style.fontSize = new StyleLength(Math.Max(14f, nativeTitle.resolvedStyle.fontSize));
                    title.style.unityFontDefinition = new StyleFontDefinition(nativeTitle.resolvedStyle.unityFontDefinition);
                    nativeTitle.AddToClassList(HiddenTitleClass);
                    nativeTitle.style.display = new StyleEnum<DisplayStyle>(DisplayStyle.None);
                }
                row.Add(title);
            }
            texts.Insert(0, row);
        }

        private static void DrawIcon(VisualElement host)
        {
            if (host == null) return;
            var icon = UQueryExtensions.Q(host, IconName, (string)null)?.TryCast<Image>();
            if (icon == null)
            {
                icon = new Image { name = IconName, pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
                icon.style.position = new StyleEnum<Position>(Position.Absolute);
                icon.style.left = new StyleLength(0f);
                icon.style.right = new StyleLength(0f);
                icon.style.top = new StyleLength(0f);
                icon.style.bottom = new StyleLength(0f);
                host.Add(icon);
            }
            // Use an Image child: the native async binder also writes the host background.
            // A dedicated child survives that write and retains the original alpha texture.
            host.style.backgroundImage = new StyleBackground(StyleKeyword.None);
            icon.image = Texture;
        }

        internal static void BindThumbnail(CosmeticOrnamentBinding binding, bool selected)
        {
            var icon = binding?.ornamentIcon;
            if (icon == null) return;
            if (!selected)
            {
                UQueryExtensions.Q(icon, IconName, (string)null)?.RemoveFromHierarchy();
                return;
            }
            DrawIcon(icon);
            if (!_thumbnailTraced)
            {
                _thumbnailTraced = true;
                MelonLogger.Msg("[JondoFix] Staff ornament thumbnail bound: catalogue ID60001, Image36x36.");
            }
        }

        internal static void TraceLoad(int argument)
        {
            if (_loadTraced) return;
            _loadTraced = true;
            MelonLogger.Msg("[JondoFix] Staff ornament LoadAndApplyOrnament hook active: argument=" + argument + ".");
        }

        internal static void BindRow(CosmeticOrnamentsTab tab, VisualElement element)
        {
            var bindings = tab.GetOrGenerateOrnamentBinding(element);
            Rebind(bindings.Item1);
            Rebind(bindings.Item2);
            Rebind(bindings.Item3);
            Rebind(bindings.Item4);
            if (!_bindingTraced)
            {
                _bindingTraced = true;
                MelonLogger.Msg("[JondoFix] Staff ornament BindItem hook active (four native collection bindings).");
            }
        }

        private static void Rebind(CosmeticOrnamentBinding binding)
        {
            if (binding == null) return;
            // The native row already bound each catalogue item and its canonical name.
            // This also covers native-inlined SetUpItem/LoadAndApplyOrnament calls.
            BindThumbnail(binding, binding.ornamentName?.text == InfiniteStaffCosmetics.TitleName);
        }

        internal static bool IsSlotSelected(Slot slot)
            => JondoFixMod.UseLocalRedirect && slot?.name == "slot_ornament" &&
               slot.data?.TryCast<Il2Cpp.hf>()?.dbpr?.id == InfiniteStaffCosmetics.OrnamentId;

        internal static void BindSlot(Slot slot)
        {
            if (slot == null || slot.name != "slot_ornament") return;
            if (!IsSlotSelected(slot))
            {
                UQueryExtensions.Q(slot, IconName, (string)null)?.RemoveFromHierarchy();
                return;
            }
            DrawIcon(slot.m_assetBack ?? slot);
            if (!_slotTraced)
            {
                _slotTraced = true;
                MelonLogger.Msg("[JondoFix] Staff ornament equipped-slot icon bound from native OrnamentData60001.");
            }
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
            if (!JondoFixMod.UseLocalRedirect) return true;
            try
            {
                StaffOrnament.TraceLoad(__0);
                if (__0 != InfiniteStaffCosmetics.OrnamentId &&
                    __1?.ornamentName?.text != InfiniteStaffCosmetics.TitleName) return true;
                StaffOrnament.BindThumbnail(__1, true);
                __result = default;
                return false;
            }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament thumbnail: " + ex.Message); return true; }
        }
    }

    [HarmonyPatch(typeof(CosmeticOrnamentsTab), nameof(CosmeticOrnamentsTab.SetUpItem))]
    internal static class StaffOrnamentItemBinding
    {
        private static void Postfix(CosmeticOrnamentBinding __1)
        {
            if (!JondoFixMod.UseLocalRedirect) return;
            try { StaffOrnament.BindThumbnail(__1, __1?.ornamentName?.text == InfiniteStaffCosmetics.TitleName); }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament item binding: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(CosmeticOrnamentsTab), nameof(CosmeticOrnamentsTab.BindItem))]
    internal static class StaffOrnamentRowBinding
    {
        private static void Postfix(CosmeticOrnamentsTab __instance, VisualElement __0)
        {
            if (!JondoFixMod.UseLocalRedirect) return;
            try { StaffOrnament.BindRow(__instance, __0); }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament row binding: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(Slot), nameof(Slot.UpdateIcon))]
    internal static class StaffOrnamentSlotLoad
    {
        private static bool Prefix(Slot __instance)
        {
            if (!JondoFixMod.UseLocalRedirect) return true;
            try
            {
                if (!StaffOrnament.IsSlotSelected(__instance))
                {
                    StaffOrnament.BindSlot(__instance);
                    return true;
                }
                __instance.m_iconCancellationTokenSource?.Cancel();
                StaffOrnament.BindSlot(__instance);
                return false;
            }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament slot: " + ex.Message); return true; }
        }
    }

    [HarmonyPatch(typeof(Slot), nameof(Slot.RefreshIcon))]
    internal static class StaffOrnamentSlotRefresh
    {
        private static void Postfix(Slot __instance)
        {
            if (!JondoFixMod.UseLocalRedirect) return;
            try { StaffOrnament.BindSlot(__instance); }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament slot refresh: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(CosmeticUi), nameof(CosmeticUi.RefreshEquipment))]
    internal static class StaffOrnamentEquipmentRefresh
    {
        private static void Postfix(CosmeticUi __instance)
        {
            if (!JondoFixMod.UseLocalRedirect) return;
            try { StaffOrnament.BindSlot(__instance.binding?.slot_ornament); }
            catch (Exception ex) { MelonLogger.Warning("[JondoFix] Staff ornament equipment refresh: " + ex.Message); }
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
