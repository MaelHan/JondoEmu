
using System;
using System.Linq;
using System.Threading.Tasks;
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
    public sealed class TebesFrigostReturnQuestTests
    {
        private const long Character=8_900_102_616;
        [Theory]
        [InlineData(686,619)]
        [InlineData(687,620)]
        [InlineData(688,621)]
        [InlineData(689,622)]
        [InlineData(690,623)]
        [InlineData(691,624)]
        [InlineData(692,625)]
        [InlineData(693,626)]
        [InlineData(1311,1309)]
        [InlineData(1312,1309)]
        [InlineData(1313,1309)]
        [InlineData(1314,1309)]
        [InlineData(1315,1310)]
        public async Task Second_victory_requires_previous_quest_and_real_boss_fight(int id,int prereq)
        {
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            DungeonManager.Initialize();
            Clean();
            var contract=FrigostReturnQuests.Contracts.Single(c=>c.Quest==id);
            var dungeon=DungeonManager.All[contract.Dungeon];
            Assert.NotEqual(0,dungeon.FirstRoom);
            Assert.NotEqual(0,dungeon.LastRoom);
            var bossDungeon=id==690?DungeonManager.All[9007]:dungeon;
            Assert.Contains(contract.Boss,bossDungeon.Bosses);
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,dungeon.FirstRoom);
            try
            {
                using var context=SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel=200;
                QuestEngine.LoadFrom(Character);
                var log=QuestEngine.Log!;
                await QuestEngine.OnMapEnteredAsync(pipe.Session,dungeon.FirstRoom,0);
                Assert.False(log.Active(id));
                var prerequisite=QuestEngine.Book!.Of(prereq)!;
                log.Restore(prereq,prerequisite.Steps.Last().Id,null,true);
                await QuestEngine.OnMapEnteredAsync(pipe.Session,dungeon.FirstRoom,0);
                Assert.True(log.Active(id));
                var obj=QuestEngine.Book.Of(id)!.Steps[0].Objectives[0];
                Assert.False(QuestHandler.MayClaimFromClient(id,obj.Id));
                var previousKamas=pipe.Session.State.Kamas;
                var previousExperience=pipe.Session.State.Experience;
                if(obj.MapId!=0)
                    await QuestEngine.OnMapEnteredAsync(pipe.Session,obj.MapId,0);
                Assert.False(log.Finished(id));
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(contract.Boss,88082199,false),true);
                Assert.False(log.Finished(id));
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(contract.Boss,bossDungeon.LastRoom,true),true);
                Assert.False(log.Finished(id));
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(contract.Boss,bossDungeon.LastRoom,false),false);
                Assert.False(log.Finished(id));
                Assert.Equal(previousKamas,pipe.Session.State.Kamas);
                Assert.Equal(previousExperience,pipe.Session.State.Experience);
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(contract.Boss,bossDungeon.LastRoom,false),true);
                Assert.True(log.Finished(id));
                var rewardedKamas=pipe.Session.State.Kamas;
                var rewardedExperience=pipe.Session.State.Experience;
                Assert.True(rewardedKamas>previousKamas);
                Assert.True(rewardedExperience>previousExperience);
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(contract.Boss,bossDungeon.LastRoom,false),true);
                await QuestEngine.OnMapEnteredAsync(pipe.Session,dungeon.FirstRoom,0);
                Assert.True(log.Finished(id));
                Assert.Equal(rewardedKamas,pipe.Session.State.Kamas);
                Assert.Equal(rewardedExperience,pipe.Session.State.Experience);
            }
            finally{Clean();}
        }

        [Theory]
        [InlineData(4240, 54, 2854)]
        [InlineData(4241, 55, 2848)]
        [InlineData(4242, 56, 2877)]
        [InlineData(4243, 57, 2924)]
        [InlineData(4244, 9007, 2967)]
        [InlineData(4244, 9008, 2967)]
        [InlineData(4245, 59, 2968)]
        [InlineData(4246, 60, 2986)]
        [InlineData(4247, 61, 2864)]
        public async Task Frigost_tour_counts_bosses_only_in_their_own_final_room(int objective, int dungeonId, int boss)
        {
            const int quest = 653;
            const int prerequisite = 650;
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            DungeonManager.Initialize();
            var bossRoom = DungeonManager.All[dungeonId].LastRoom;
            Assert.Contains(boss, DungeonManager.All[dungeonId].Bosses);
            Assert.Contains(bossRoom, QuestEngine.Bindings.Of(objective)!.FightMaps);
            Clean();

            await using var pipe = await ClientPipe.OpenAsync(Character, Character, bossRoom);
            try
            {
                using var context = SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel = 200;
                QuestEngine.LoadFrom(Character);
                var log = QuestEngine.Log!;
                var previousQuest = QuestEngine.Book!.Of(prerequisite)!;
                log.Restore(prerequisite, previousQuest.Steps.Last().Id, null, true);
                Assert.True(await QuestEngine.StartAsync(pipe.Session, quest));

                await QuestWatcher.FightEndedAsync(pipe.Session, Fight(boss, 88082199, false), true);
                Assert.False(log.ObjectiveDone(objective));
                var otherDungeon = DungeonManager.All[dungeonId == 54 ? 55 : 54];
                await QuestWatcher.FightEndedAsync(pipe.Session, Fight(boss, otherDungeon.LastRoom, false), true);
                Assert.False(log.ObjectiveDone(objective));
                await QuestWatcher.FightEndedAsync(pipe.Session, Fight(boss, bossRoom, true), true);
                Assert.False(log.ObjectiveDone(objective));

                await QuestWatcher.FightEndedAsync(pipe.Session, Fight(boss, bossRoom, false), true);
                Assert.True(log.ObjectiveDone(objective));
                Assert.False(log.Finished(quest));
            }
            finally { Clean(); }
        }

        private static FightInstance Fight(int boss,long map,bool soul)
        {
            var fight=new FightInstance(Character,map,0){SoulStoneFight=soul};
            fight.AddPlayer(new Fighter{Id=Character,Level=200,MaxHP=1000,CurrentHP=1000});
            fight.AddMonster(new Fighter{Id=-1,MonsterId=boss,GradeIndex=0,IsMonster=true,MaxHP=100,CurrentHP=0,Level=200});
            return fight;
        }
        private static void Clean()
        {
            using var db=new SqliteConnection(DatabaseManager.WorldConnectionString);
            db.Open();
            using var cmd=db.CreateCommand();
            cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c;";
            cmd.Parameters.AddWithValue("$c",Character);
            cmd.ExecuteNonQuery();
        }
    }
}

