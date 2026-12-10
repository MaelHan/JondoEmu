using System;
using HarmonyLib;
using Il2CppCore.DataCenter;
using Il2CppCore.DataCenter.Metadata.Appearance;
using Il2CppCore.Localization.Utils;
using Jondo.Shared;
using MelonLoader;

namespace JondoFix
{
    // Register a definition for every observer, while limiting its collection tile to staff.
    [HarmonyPatch(typeof(DataCenterModule), "get_titlesDataRoot")]
    internal static class StaffTitle
    {
        private static bool _warned;
        internal static bool Registered { get; private set; }

        private static void Postfix(TitlesDataRoot __result)
        {
            if (!JondoFixMod.UseLocalRedirect || __result == null || __result.objectsById == null) return;
            try
            {
                var entries = __result.objectsById;
                TitleData title;
                if (entries.ContainsKey(InfiniteStaffCosmetics.TitleId))
                {
                    title = entries[InfiniteStaffCosmetics.TitleId];
                    if (title.nameMaleId != InfiniteStaffCosmetics.TitleNameKey
                        || title.nameFemaleId != InfiniteStaffCosmetics.TitleNameKey)
                    {
                        if (!_warned)
                        {
                            _warned = true;
                            MelonLogger.Warning("[JondoFix] Reserved staff title ID is already in use; leaving the native definition intact.");
                        }
                        return;
                    }
                }
                else
                {
                    title = new TitleData
                    {
                        id = InfiniteStaffCosmetics.TitleId,
                        nameMaleId = InfiniteStaffCosmetics.TitleNameKey,
                        nameFemaleId = InfiniteStaffCosmetics.TitleNameKey,
                        categoryId = InfiniteStaffCosmetics.TitleCategoryId
                    };
                    entries.Add(InfiniteStaffCosmetics.TitleId, title);
                }
                title.visible = InfiniteStaffCosmetics.VisibleInLocalCollection();
                Registered = true;
            }
            catch (Exception ex)
            {
                if (_warned) return;
                _warned = true;
                MelonLogger.Warning("[JondoFix] Could not register the staff title: " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(LocalizationAccessor), "TryGetLocalization",
        new Type[] { typeof(int), typeof(string) },
        new ArgumentType[] { ArgumentType.Normal, ArgumentType.Out })]
    internal static class StaffTitleNumericLocalization
    {
        private static bool Prefix(int key, ref string localization, ref bool __result)
        {
            if (!JondoFixMod.UseLocalRedirect || !StaffTitle.Registered || key != InfiniteStaffCosmetics.TitleNameId) return true;
            localization = InfiniteStaffCosmetics.TitleName;
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(LocalizationAccessor), "TryGetLocalization",
        new Type[] { typeof(string), typeof(string) },
        new ArgumentType[] { ArgumentType.Normal, ArgumentType.Out })]
    internal static class StaffTitleStringLocalization
    {
        private static bool Prefix(string key, ref string localization, ref bool __result)
        {
            if (!JondoFixMod.UseLocalRedirect || !StaffTitle.Registered || key != InfiniteStaffCosmetics.TitleNameKey) return true;
            localization = InfiniteStaffCosmetics.TitleName;
            __result = true;
            return false;
        }
    }
}
