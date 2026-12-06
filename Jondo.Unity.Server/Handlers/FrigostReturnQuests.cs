
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;

namespace Jondo.Unity.Server.Handlers
{
    /// <summary>The thirteen return-to-dungeon quests of Frigost, completed by a second victory.
    /// Their client catalogue objectives identify exit maps, some of which are also accessible
    /// without beating the boss. Never finish them on arrival or in an arena soul fight.</summary>
    internal static class FrigostReturnQuests
    {
        internal sealed record Contract(int Dungeon, int Quest, int Objective, int Boss);
        internal static readonly Contract[] Contracts =
        {
            new(54,686,4509,2854), new(55,687,4510,2848), new(56,688,4511,2877),
            new(57,689,4512,2924), new(58,690,4513,2967), new(59,691,4514,2968),
            new(60,692,4515,2986), new(61,693,4516,2864),
            new(70,1311,7172,3397), new(67,1312,7173,3409), new(68,1313,7174,3384),
            new(69,1314,7175,3391), new(71,1315,7176,3416)
        };
        internal static bool IsContract(int quest) => Contracts.Any(c=>c.Quest==quest);
        internal static async Task OnEnteredAsync(GameSession session,long map)
        {
            foreach(var c in Contracts)
            {
                if(!DungeonManager.All.TryGetValue(c.Dungeon,out var d) || d.FirstRoom==0 || d.FirstRoom!=map)
                    continue;
                if(Quests.MayTake(c.Quest)) await Quests.StartAsync(session,c.Quest);
            }
        }

        internal static async Task OnWonAsync(GameSession session,long map,IReadOnlyDictionary<int,int> beaten)
        {
            foreach(var c in Contracts)
            {
                if(Quests.Log?.Active(c.Quest)!=true || !beaten.ContainsKey(c.Boss)) continue;
                // The Tengu's transition room splits the catalogue dungeon into two authored boss encounters.
                var ids=c.Dungeon==58 ? new[]{9007,9008} : new[]{c.Dungeon};
                if(!ids.Any(id=>DungeonManager.All.TryGetValue(id,out var d) && d.LastRoom!=0 && d.LastRoom==map)) continue;
                await Quests.TickAsync(session,c.Quest,c.Objective);
            }
        }
    }
}

