using System;

namespace Jondo.Shared
{
    // Private catalogue IDs. Both the server and JondoFix compile this definition.
    // These are cosmetics only; account privileges always come from the server.
    internal static class InfiniteStaffCosmetics
    {
        internal const int TitleId = 60000;
        internal const int OrnamentId = 60001;
        internal const string TitleName = "Ankama Dofus Infinite";
        internal const int TitleNameId = 1900060000;
        internal const string TitleNameKey = "1900060000";
        // Existing, visible native title category (the installed catalogue's title 214).
        internal const int TitleCategoryId = 1;

        // Presentation only. Forging this environment value cannot grant or equip the items.
        internal static bool VisibleInLocalCollection()
        {
            return int.TryParse(Environment.GetEnvironmentVariable("JONDO_ACCOUNT_ROLE"), out int role)
                && (role == 2 || role == 5);
        }
    }
}
