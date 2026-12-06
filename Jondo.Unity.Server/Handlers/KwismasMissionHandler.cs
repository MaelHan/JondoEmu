using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.World.Quests;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Server.Handlers
{
    /// <summary>Felix Nowel's daily dungeon missions. Native client quest IDs, boss drops and rewards
    /// are preserved; the shared daily limit, quest chain and reroll are server-side.</summary>
    public static class KwismasMissionHandler
    {
        public const int Felix = 1232, Star = 876, Tonus = 890, Stars = 878, Order = 10915;
        public const long Map = 88082199;
        private const int SmallCrate = 10917, LargeCrate = 10919, Gift = 27736;
        private const string Counter = "kwismas-mission";
        private const int Visited = 1, LastPaid = 2, IssuedAt = 3;
        private static readonly int[] Preparations = {881,887,888};
        private static readonly int[] Merry = Enumerable.Range(495,29).Concat(Enumerable.Range(882,5)).ToArray();
        internal static IReadOnlyList<int> AllMissions { get; } = Preparations.Concat(Merry).ToArray();
        private static DateTime Now => Almanax.Clock();
        internal static int SeasonOf(DateTime date) => date.Month == 1 ? date.Year-1 : date.Year;
        internal static long DayOf(DateTime date) => Almanax.DayKey(QuestResets.Daily(date));
        internal static bool IsMission(int id) => AllMissions.Contains(id);
        private static bool EventOn => SeasonalEvents.IsOn(SeasonalEvents.Kwismas, Now);
        private static bool HasVisited => Achievements.Tally(Counter,Visited)==SeasonOf(Now);
        private static bool PaidToday => Achievements.Tally(Counter,LastPaid)==DayOf(Now);
        public static bool Owns(int npc,long map) => npc==Felix && map==Map;

        public static void OnMapEntered(int subarea)
        {
            if (!EventOn || SessionContext.State.CharacterId<=0 ||
                subarea is not (320 or 321 or 757 or 758 or 759 or 760) || HasVisited) return;
            Achievements.SetTally(Counter,Visited,SeasonOf(Now));
        }

        internal static bool CanStartSeasonQuest(int id)
        {
            if (!IsMission(id) && id!=Star && id!=Tonus) return true;
            if (!EventOn || !HasVisited) return false;
            if (id==Star) return true;
            if (PaidToday) return false;
            return id==Tonus || CurrentMission()==0;
        }

        internal static int CurrentMission() =>
            AllMissions.FirstOrDefault(id=>QuestEngine.Log?.Active(id)==true);

        internal static int PreparationFor(int level) => level<20 ? 0 : level<=80 ? 881 : level<=140 ? 887 : 888;

        internal static IReadOnlyList<int> VariantsFor(int level, int exclude=0)
        {
            if (level<20 || level>200) return Array.Empty<int>();
            var book=QuestEngine.Book;
            return Merry.Where(id=>id!=exclude && book?.Of(id) is { } q
                && level>=q.LevelMin && level<=q.LevelMax).ToArray();
        }
        private static bool ReadyForHandIn(int mission)
        {
            var step=QuestEngine.Book?.Of(mission)?.Steps.SingleOrDefault();
            var log=QuestEngine.Log;
            return mission!=0 && log?.Active(mission)==true && step!=null
                && step.Objectives.Take(step.Objectives.Count-1).All(o=>log.ObjectiveDone(o.Id))
                && Crate()!=0;
        }
        private static int Crate()
        {
            for(int id=LargeCrate;id>=SmallCrate;id--)
                if(Equipment.HowMany(id)>0)return id;
            return 0;
        }
        internal static bool CanReroll(DateTime now)
        {
            long issued=Achievements.Tally(Counter,IssuedAt);
            return issued>0 && now.Ticks>=issued && now.Ticks-issued>=TimeSpan.FromHours(2).Ticks;
        }
        public static List<int> Offered()
        {
            var result=new List<int>();
            if(!EventOn || !HasVisited || PaidToday || SessionContext.State.CharacterLevel<20 || CurrentMission()!=0) return result;
            if(QuestEngine.MayTake(Star)) result.Add(Star);
            else if(QuestEngine.Log?.Active(Star)==true) result.Add(PreparationFor(SessionContext.State.CharacterLevel));
            else result.AddRange(VariantsFor(SessionContext.State.CharacterLevel));
            return result;
        }
        public static (long Question,long[] Replies) Opening()
        {
            if(!EventOn || !HasVisited || SessionContext.State.CharacterLevel<20) return (10523,Array.Empty<long>());
            int current=CurrentMission();
            if(current!=0)
            {
                if(ReadyForHandIn(current)) return (7607,new long[]{Preparations.Contains(current)?11561:7610});
                return (7607,CanReroll(Now) && Crate()==0 ? new long[]{7607,7611} : new long[]{7611});
            }
            if(PaidToday) return (7612,Array.Empty<long>());
            return (7603,new long[]{7604});
        }
        private static async Task<bool> StartMission(GameSession session,bool reroll=false,int exclude=0)
        {
            if(!EventOn || !HasVisited || PaidToday || CurrentMission()!=0) return false;
            var log=QuestEngine.Log;
            if(log==null)return false;
            if(!log.Active(Tonus) && !await QuestEngine.StartAsync(session,Tonus))return false;
            if(!reroll && QuestEngine.MayTake(Star)) await QuestEngine.StartAsync(session,Star);
            int level=session.State.CharacterLevel;
            int id=0;
            if(!reroll && log.Active(Star)) id=PreparationFor(level);
            else
            {
                int oldBoss=QuestEngine.Book?.Of(exclude)?.Steps[0].Objectives[0].MonsterId??0;
                var candidates=VariantsFor(level,exclude).Where(QuestEngine.MayTake).ToArray();
                var different=candidates.Where(x=>QuestEngine.Book?.Of(x)?.Steps[0].Objectives[0].MonsterId!=oldBoss).ToArray();
                if(different.Length>0)candidates=different;
                if(candidates.Length>0)id=candidates[Random.Shared.Next(candidates.Length)];
            }
            if(id==0 || !await QuestEngine.StartAsync(session,id))return false;
            Achievements.SetTally(Counter,IssuedAt,Now.Ticks);
            if(Equipment.HowMany(Order)==0)await Equipment.GiveAsync(session,Order,1);
            // The chosen boss comes from the quest definition. Refill just its keyring entry.
            int boss=QuestEngine.Book?.Of(id)?.Steps[0].Objectives[0].MonsterId??0;
            var dungeon=DungeonManager.All.Values.Where(d=>d.BaseId==0 && d.Bosses.Contains(boss) && d.OnKeyring)
                .OrderBy(d=>d.Id).FirstOrDefault();
            if(dungeon!=null && Equipment.HowMany(10207)>0)
                DungeonKeyring.Refill(session.CharacterId,dungeon.Id);
            return true;
        }
        internal static async Task<bool> HandInAsync(GameSession session)
        {
            using var context=SessionContext.Push(session);
            if(!EventOn || !HasVisited || PaidToday || session.State.MapId!=Map) return false;
            int mission=CurrentMission();
            if(!ReadyForHandIn(mission))return false;
            var log=QuestEngine.Log!;
            var step=QuestEngine.Book!.Of(mission)!.Steps.Single();
            int crate=Crate();
            if(!await Equipment.TakeAsync(session.Stream,crate,1))return false;
            if(!await Equipment.GiveAsync(session,Gift,crate-SmallCrate+1))
            {
                await Equipment.GiveAsync(session,crate,1);
                return false;
            }
            if(Equipment.HowMany(Order)>0)await Equipment.TakeAsync(session.Stream,Order,1);
            await QuestEngine.TickAsync(session,mission,step.Objectives.Last().Id);
            if(!log.Finished(mission))return false;
            Achievements.SetTally(Counter,LastPaid,DayOf(Now));
            Achievements.SetTally(Counter,IssuedAt,0);
            if(log.Active(Tonus))await QuestEngine.TickAsync(session,Tonus,5456);
            if(Preparations.Contains(mission) && log.Active(Star))
            {
                int next=new[]{5387,5388,5389}.FirstOrDefault(o=>!log.ObjectiveDone(o));
                if(next!=0)await QuestEngine.TickAsync(session,Star,next);
            }
            return true;
        }
        public static async Task<(long Question,long[] Replies)> ReplyAsync(GameSession session,long reply)
        {
            using var context=SessionContext.Push(session);
            var state=session.State;
            long line=state.OpenDialogueMessage;
            if(!Owns(state.OpenDialogueNpcId,state.OpenDialogueMapId) || state.MapId!=Map || !EventOn || !HasVisited)
                return (0,Array.Empty<long>());
            if(line==7603 && reply==7604 && CurrentMission()==0 && !PaidToday)
                return (7604,new long[]{7605});
            if(line==7604 && reply==7605 && CurrentMission()==0 && !PaidToday)
                return (7605,new long[]{7606});
            if(line==7605 && reply==7606 && await StartMission(session))
                return (7606,Array.Empty<long>());
            if(line==7607 && reply is 7610 or 11561 && await HandInAsync(session))
                return (7610,Array.Empty<long>());
            if(line==7607 && reply==7607 && CurrentMission()!=0 && !PaidToday && Crate()==0 && CanReroll(Now))
            {
                int old=CurrentMission();
                // Do not validate a cancelled mission, or pay its rewards.
                QuestEngine.Forget(old);
                FollowedQuests.Unfollow(session.CharacterId,old);
                await QuestEngine.SendJournalAsync(session);
                if(await StartMission(session,reroll:true,exclude:old))return (7608,Array.Empty<long>());
            }
            return (0,Array.Empty<long>());
        }
    }
}
