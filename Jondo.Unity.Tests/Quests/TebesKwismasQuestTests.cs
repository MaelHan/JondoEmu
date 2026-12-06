using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Launcher;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Jondo.Unity.World.Fights;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine=Jondo.Unity.Server.Managers.Quests;
namespace Jondo.Unity.Tests.Quests
{
    [Collection(AlmanaxTests.AlmanaxClock)]
    public sealed class TebesKwismasQuestTests
    {
        private const long Character=8_900_102_614, Map=88082199;
        private const string Counter="kwismas-mission";
        private static void Prepare()
        {
            Assert.True(File.Exists(Paths.WorldDb));
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            DungeonManager.Initialize();
            Clean();
        }
        [Fact]
        public void All_37_missions_are_daily_and_require_dungeon_combat()
        {
            Prepare();
            Assert.Equal(37,KwismasMissionHandler.AllMissions.Count);
            foreach (int id in KwismasMissionHandler.AllMissions)
            {
                var quest=QuestEngine.Book!.Of(id)!;
                Assert.Equal(1,quest.RepeatType);
                Assert.True(quest.Steps[0].Objectives[0].DungeonOnly);
                Assert.Contains(DungeonManager.All.Values,d=>d.Bosses.Contains(quest.Steps[0].Objectives[0].MonsterId));
            }
            Assert.Equal(new[]{6,6,6,7,4,5},new[]{30,60,90,120,150,180}.Select(n=>KwismasMissionHandler.VariantsFor(n).Count));
            Assert.Equal(881,KwismasMissionHandler.PreparationFor(80));
            Assert.Equal(887,KwismasMissionHandler.PreparationFor(81));
            Assert.Equal(888,KwismasMissionHandler.PreparationFor(141));
            Assert.Equal(SeasonalEvents.Kwismas,SeasonalEvents.Canonical(996));
            Assert.Equal(KwismasMissionHandler.DayOf(new DateTime(2026,12,16,6,59,0)),KwismasMissionHandler.DayOf(new DateTime(2026,12,15,7,0,0)));
            Assert.NotEqual(KwismasMissionHandler.DayOf(new DateTime(2026,12,16,7,0,0)),KwismasMissionHandler.DayOf(new DateTime(2026,12,16,6,59,0)));
        }
        [Fact]
        public async Task Preparations_require_real_dungeon_then_crate_and_three_days()
        {
            Prepare();
            var old=Almanax.Clock;
            var oldQuestClock=Jondo.Unity.World.Quests.QuestLog.Clock;
            var date=new DateTime(2026,12,16,12,0,0);
            Almanax.Clock=()=>date;
            Jondo.Unity.World.Quests.QuestLog.Clock=()=>date;
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,Map);
            try
            {
                using var context=SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel=80;
                QuestEngine.LoadFrom(Character);
                var log=QuestEngine.Log!;
                Assert.False(KwismasMissionHandler.CanStartSeasonQuest(890));
                KwismasMissionHandler.OnMapEntered(320);
                Assert.True(KwismasMissionHandler.CanStartSeasonQuest(890));
                log.Restore(878,1465,null,false);
                // Offer, accept, choose mission using the game's own reply IDs.
                for (int day=0;day<3;day++)
                {
                    Assert.Equal(7603,KwismasMissionHandler.Opening().Question);
                    Assert.Equal(7604,(await Reply(pipe,7603,7604)).Question);
                    Assert.Equal(7605,(await Reply(pipe,7604,7605)).Question);
                    Assert.Equal(7606,(await Reply(pipe,7605,7606)).Question);
                    Assert.True(log.Active(890));
                    Assert.True(log.Active(881));
                    Assert.True(log.Active(876));
                    Assert.Equal(1,Equipment.HowMany(10915));
                    Assert.False(await KwismasMissionHandler.HandInAsync(pipe.Session));
                    await QuestWatcher.FightEndedAsync(pipe.Session,Fight(797,Map,false),true);
                    Assert.False(log.ObjectiveDone(5368));
                    long room=DungeonManager.All.Values.First(d=>d.BaseId==0 && d.Bosses.Contains(797)).LastRoom;
                    Assert.NotEqual(0,room);
                    await QuestWatcher.FightEndedAsync(pipe.Session,Fight(797,room,true),true);
                    Assert.False(log.ObjectiveDone(5368));
                    await QuestWatcher.FightEndedAsync(pipe.Session,Fight(797,room,false),true);
                    Assert.True(log.ObjectiveDone(5368));
                    pipe.Session.State.MapId=94116864;
                    await QuestEngine.OnMapEnteredAsync(pipe.Session,94116864,297);
                    Assert.True(log.ObjectiveDone(5369));
                    pipe.Session.State.MapId=Map;
                    await QuestEngine.OnTalkingToAsync(pipe.Session,1232);
                    Assert.False(log.ObjectiveDone(5370));
                    Assert.False(await KwismasMissionHandler.HandInAsync(pipe.Session));
                    Add(10917+day);
                    Assert.True(await KwismasMissionHandler.HandInAsync(pipe.Session));
                    Assert.True(log.Finished(881));
                    Assert.True(log.Finished(890));
                    Assert.True(log.ObjectiveDone(5387+day));
                    Assert.Equal((day+1)*(day+2)/2,Equipment.HowMany(27736));
                    Assert.Equal(day+1,Equipment.HowMany(13009));
                    Assert.Equal(0,Equipment.HowMany(10915));
                    Assert.False(await KwismasMissionHandler.HandInAsync(pipe.Session));
                    Assert.Equal(7612,KwismasMissionHandler.Opening().Question);
                    date=date.AddDays(1);
                }
                Assert.True(log.Finished(876));
                Assert.Equal(1,Equipment.HowMany(12870));
            }
            finally{Almanax.Clock=old;Jondo.Unity.World.Quests.QuestLog.Clock=oldQuestClock;Clean();}
        }
        [Fact]
        public async Task Reroll_after_two_hours_replaces_one_mission_without_rewards()
        {
            Prepare();
            var old=Almanax.Clock;
            var date=new DateTime(2026,12,16,12,0,0);
            Almanax.Clock=()=>date;
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,Map);
            try
            {
                using var context=SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel=120;
                QuestEngine.LoadFrom(Character);
                KwismasMissionHandler.OnMapEntered(320);
                var log=QuestEngine.Log!;
                log.Restore(878,1465,null,false);
                Assert.Equal(7606,(await Reply(pipe,7605,7606)).Question);
                Assert.True(log.Active(887));
                date=date.AddMinutes(119);
                Assert.DoesNotContain(7607L,KwismasMissionHandler.Opening().Replies);
                date=date.AddMinutes(1);
                Assert.Contains(7607L,KwismasMissionHandler.Opening().Replies);
                Assert.Equal(7608,(await Reply(pipe,7607,7607)).Question);
                Assert.Null(log.Run(887));
                Assert.Contains(KwismasMissionHandler.CurrentMission(),KwismasMissionHandler.VariantsFor(120));
                Assert.True(log.Active(890));
                Assert.Equal(1,Equipment.HowMany(10915));
                Assert.Equal(0,Equipment.HowMany(27736));
                Assert.Equal(0,Equipment.HowMany(12870));
            }
            finally{Almanax.Clock=old;Clean();}
        }
        private static Task<(long Question,long[] Replies)> Reply(ClientPipe pipe,long line,long reply)
        {
            pipe.Session.State.MapId=Map;
            pipe.Session.State.OpenDialogueNpcId=1232;
            pipe.Session.State.OpenDialogueMapId=Map;
            pipe.Session.State.OpenDialogueMessage=line;
            return KwismasMissionHandler.ReplyAsync(pipe.Session,reply);
        }
        private static FightInstance Fight(int boss,long map,bool soul)
        {
            var fight=new FightInstance(Character,map,0){SoulStoneFight=soul};
            fight.AddPlayer(new Fighter{Id=Character,Level=80,MaxHP=1000,CurrentHP=1000});
            fight.AddMonster(new Fighter{Id=-1,MonsterId=boss,GradeIndex=0,IsMonster=true,MaxHP=100,CurrentHP=0,Level=80});
            return fight;
        }
        private static void Add(int template)
        {
            long uid=DatabaseManager.NextItemUid();
            Assert.True(DatabaseManager.InsertCharacterItem(uid,Character,template,1,Equipment.Bag,""));
            Equipment.Add(uid,template,1,Equipment.Bag,"");
        }
        private static void Clean()
        {
            using var db=new SqliteConnection(DatabaseManager.WorldConnectionString);
            db.Open();
            using var cmd=db.CreateCommand();
            cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c; DELETE FROM CharacterKeyring WHERE CharacterId=$c;";
            cmd.Parameters.AddWithValue("$c",Character);
            cmd.ExecuteNonQuery();
        }
    }
}
