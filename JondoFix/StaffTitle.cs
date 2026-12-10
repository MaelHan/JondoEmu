using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppCore.DataCenter;
using Il2CppCore.DataCenter.Metadata.Appearance;
using Il2CppCore.Localization.Utils;
using Il2CppCore.Localization;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Jondo.Shared;
using MelonLoader;

namespace JondoFix
{
    // Register a definition for every observer, while limiting its collection tile to staff.
    [HarmonyPatch(typeof(DataCenterModule), "get_titlesDataRoot")]
    internal static class StaffTitle
    {
        private static bool _warned;
        private static bool _nameResolved;
        internal static bool Registered { get; private set; }

        // IL2CPP inlines the lower LocalizationAccessor on several native call paths.
        // Resolve the reserved key at the public facade too, before search/sort/tooltip use it.
        internal static bool ResolveName(string key, ref string value)
        {
            if (!JondoFixMod.UseLocalRedirect || key != InfiniteStaffCosmetics.TitleNameKey) return false;
            value = InfiniteStaffCosmetics.TitleName;
            if (!_nameResolved)
            {
                _nameResolved = true;
                MelonLogger.Msg("[JondoFix] Staff title name resolved through LocalizedStringUtilities.");
            }
            return true;
        }

        internal static bool ResolveName(long key, ref string value)
            => key == InfiniteStaffCosmetics.TitleNameId
                && ResolveName(InfiniteStaffCosmetics.TitleNameKey, ref value);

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

    // Patch only actual native overloads. The extra System.String[] overloads in the
    // interop assembly are generated managed conveniences, not independent native methods.
    [HarmonyPatch]
    internal static class StaffTitleStringFacade
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var type = typeof(LocalizedStringUtilities);
            yield return AccessTools.Method(type, "Localized", new[] { typeof(string) });
            yield return AccessTools.Method(type, "Localized", new[] { typeof(string), typeof(Il2CppStringArray) });
            yield return AccessTools.Method(type, "GetLocalized", new[] { typeof(string) });
            yield return AccessTools.Method(type, "GetLocalized", new[] { typeof(string), typeof(Il2CppStringArray) });
        }

        private static bool Prefix(string __0, ref string __result)
            => !StaffTitle.ResolveName(__0, ref __result);
    }

    [HarmonyPatch]
    internal static class StaffTitleIntegerFacade
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var type = typeof(LocalizedStringUtilities);
            yield return AccessTools.Method(type, "GetLocalized", new[] { typeof(int) });
            yield return AccessTools.Method(type, "GetLocalized", new[] { typeof(int), typeof(Il2CppStringArray) });
        }

        private static bool Prefix(int __0, ref string __result)
            => !StaffTitle.ResolveName(__0, ref __result);
    }

    [HarmonyPatch(typeof(LocalizedStringUtilities), "GetLocalized", new[] { typeof(uint) })]
    internal static class StaffTitleUnsignedFacade
    {
        private static bool Prefix(uint __0, ref string __result)
            => !StaffTitle.ResolveName(__0, ref __result);
    }
}
