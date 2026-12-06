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
    public sealed class TebesEarlyWorldQuestTests
    {
        private const long Character=8_900_102_617;
        private const long Emma=188743687, Inn=192413696, Diestezik=191106050, Treasure=128452097, Farm=192937992;
        private static void Prepare()
        {
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            Npcs.Initialize();
            DungeonManager.Initialize();
            Clean();
        }

        [Theory]
        [InlineData(896,1577,188743687L,11444,36715,928,193729536L,193730560L,188743687L,12718,5524,5525)]
        [InlineData(2005,4370,192937992L,30441,36696,799,190318592L,190318594L,192413696L,36703,13795,13796)]
        public async Task First_dungeon_missions_require_a_real_victory_then_return(int quest,int npc,long giver,int message,int accept,int boss,long bossMap,long exit,long endMap,int report,int killObjective,int exitObjective)
        {
            Prepare();
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,giver);
            try
            {
                using var scope=SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel=20;
                QuestEngine.LoadFrom(Character);
                var log=QuestEngine.Log!;
                Assert.Contains(Npcs.OnMap(giver),n=>n.NpcId==npc);
                Assert.Contains(quest,QuestEngine.OfferedRightNowBy(npc,giver));
                await Reply(pipe,npc,giver,message,accept);
                Assert.True(log.Active(quest));
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(boss,bossMap,true),true);
                Assert.False(log.ObjectiveDone(killObjective));
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(boss,bossMap,false),true);
                Assert.True(log.ObjectiveDone(killObjective));
                Assert.Equal(exit,DungeonHandler.AfterAWinIn(bossMap).Map);
                pipe.Session.State.MapId=exit;
                await QuestEngine.OnMapEnteredAsync(pipe.Session,exit,0);
                Assert.True(log.ObjectiveDone(exitObjective));
                await Reply(pipe,npc,endMap,npc==1577?11439:30437,report);
                Assert.True(log.Finished(quest));
            }
            finally{Clean();}
        }

        [Fact]
        public async Task Treasure_intro_arrival_then_meet_the_whole_family()
        {
            Prepare();
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,Diestezik);
            try
            {
                using var scope=SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel=19;
                QuestEngine.LoadFrom(Character);
                var log=QuestEngine.Log!;
                Assert.DoesNotContain(1482,QuestEngine.OfferedRightNowBy(2354,Diestezik));
                pipe.Session.State.CharacterLevel=20;
                Assert.Contains(1482,QuestEngine.OfferedRightNowBy(2354,Diestezik));
                await Reply(pipe,2354,Diestezik,17481,20933);
                Assert.True(log.Active(1482));
                await QuestEngine.OnMapEnteredAsync(pipe.Session,Inn,95);
                Assert.False(log.Finished(1482));
                pipe.Session.State.MapId=Treasure;
                await QuestEngine.OnMapEnteredAsync(pipe.Session,Treasure,68);
                Assert.True(log.Finished(1482));
                foreach(var npc in new[]{2345,2346,2347,2348})Assert.Contains(Npcs.OnMap(Treasure),n=>n.NpcId==npc);
                Assert.Contains(1483,QuestEngine.OfferedRightNowBy(2345,Treasure));
                await Reply(pipe,2345,Treasure,59929,82208);
                Assert.True(log.Active(1483));
                await Reply(pipe,2345,Treasure,59923,82206);
                Assert.False(log.Finished(1483));
                await Reply(pipe,2348,Treasure,17514,20975);
                Assert.True(log.ObjectiveDone(8340));
                await Reply(pipe,2346,Treasure,17488,20944);
                Assert.True(log.ObjectiveDone(8338));
                await Reply(pipe,2347,Treasure,17504,20962);
                Assert.True(log.ObjectiveDone(8339));
                await Reply(pipe,2345,Treasure,59923,82206);
                Assert.True(log.Finished(1483));
            }
            finally{Clean();}
        }

        private static async Task Reply(ClientPipe pipe,int npc,long map,int message,int reply)
        {
            pipe.Session.State.MapId=map;
            pipe.Session.State.OpenDialogueNpcId=npc;
            pipe.Session.State.OpenDialogueMapId=map;
            pipe.Session.State.OpenDialogueMessage=message;
            await NpcHandler.ReplyAsync(pipe.Session,new(reply));
        }

        private static FightInstance Fight(int boss,long map,bool soul)
        {
            var fight=new FightInstance(Character,map,0){SoulStoneFight=soul};
            fight.AddPlayer(new Fighter{Id=Character,Level=20,MaxHP=250,CurrentHP=250});
            fight.AddMonster(new Fighter{Id=-1,MonsterId=boss,GradeIndex=0,IsMonster=true,MaxHP=100,CurrentHP=0,Level=20});
            return fight;
        }

        private static void Clean()
        {
            using var db=new SqliteConnection(DatabaseManager.WorldConnectionString);
            db.Open();
            using var cmd=db.CreateCommand();
            cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c; DELETE FROM CharacterElements WHERE CharacterId=$c;";
            cmd.Parameters.AddWithValue("$c",Character);
            cmd.ExecuteNonQuery();
        }
    }
}

