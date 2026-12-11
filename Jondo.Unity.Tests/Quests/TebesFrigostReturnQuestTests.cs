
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

