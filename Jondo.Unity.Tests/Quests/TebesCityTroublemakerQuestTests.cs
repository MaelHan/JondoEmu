using System;
using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Jondo.Unity.World.Fights;
using Jondo.Unity.World.Quests;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine=Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.Quests;

[Collection(AlmanaxTests.AlmanaxClock)]
public sealed class TebesCityTroublemakerQuestTests
{
    private const long Character = 8_900_102_618;

    [Theory]
    [InlineData(1421,2157,217318404L,16047,18978,16050,18983,7893,2159,212601349L,3491,18987,2160,212599296L,3490,18989,2161,212598789L,3489,18991,1)]
    [InlineData(1422,2158,216530944L,16059,18994,16062,18999,7897,2162,212864005L,3494,19003,2163,212860931L,3493,19005,2164,212861697L,3492,19007,2)]
    public async Task City_event_is_gated_and_requires_three_victories_and_report(int quest,int giver,long city,int offer,int accept,int ready,int report,int first,int n1,long m1,int f1,int r1,int n2,long m2,int f2,int r2,int n3,long m3,int f3,int r3,int side)
    {
        var previous=Almanax.Clock;
        try
        {
            QuestEngine.Load(); QuestEngine.ReloadContent(); DatabaseManager.EnsureProgressionTables();
            Npcs.Initialize(); Almanax.Load(); Clean();
            var book=new QuestCatalogue();
            Assert.Equal(city,book.Objective(first+3)!.MapId);
            Assert.True(book.Of(quest)!.Repeatable);
            var day = new DateTime(2026,9,12,12,0,0);
            Almanax.Clock=()=>day;
            Assert.Equal(123, Almanax.Today()!.Id);
            Alignments.Set(Character,side==1?Alignments.Bonta:Alignments.Brakmar,0);
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,city);
            using var scope=SessionContext.Push(pipe.Session);
            pipe.Session.State.CharacterLevel=19;
            QuestEngine.LoadFrom(Character);
            var log=QuestEngine.Log!;
            Assert.DoesNotContain(quest,QuestEngine.OfferedRightNowBy(giver,city));
            pipe.Session.State.CharacterLevel=20;
            Alignments.Set(Character,Alignments.Neutral,0);
            Assert.DoesNotContain(quest,QuestEngine.OfferedRightNowBy(giver,city));
            Alignments.Set(Character,side==1?Alignments.Bonta:Alignments.Brakmar,0);
            Almanax.Clock=()=>day.AddDays(1);
            Assert.DoesNotContain(quest,QuestEngine.OfferedRightNowBy(giver,city));
            Almanax.Clock=()=>day;
            Assert.Contains(Npcs.OnMap(city),n=>n.NpcId==giver);
            Assert.Contains(quest,QuestEngine.OfferedRightNowBy(giver,city));
            Assert.Null(NpcFights.For(n1,m1,r1));
            await Reply(pipe,giver,city,offer,accept);
            Assert.True(log.Active(quest));
            await Reply(pipe,giver,city,ready,report);
            Assert.False(log.Finished(quest));
            int i=0;
            foreach(var (npc,map,monster,attack) in new[]{(n1,m1,f1,r1),(n2,m2,f2,r2),(n3,m3,f3,r3)})
            {
                pipe.Session.State.MapId=map;
                Assert.Contains(Npcs.OnMap(map),n=>n.NpcId==npc);
                var configured=NpcFights.For(npc,map,attack);
                Assert.NotNull(configured); Assert.True(configured!.ByLevel); Assert.Equal(monster,Assert.Single(configured.Monsters).Monster);
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(monster,map),false);
                Assert.False(log.ObjectiveDone(first+i));
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(monster,map),true);
                Assert.True(log.ObjectiveDone(first+i));
                Assert.Null(NpcFights.For(npc,map,attack));
                Assert.DoesNotContain(Npcs.OnMap(map),n=>n.NpcId==npc);
                i++;
            }
            Assert.False(log.Finished(quest));
            await Reply(pipe,giver,city,ready,report);
            Assert.True(log.Finished(quest));
            Assert.Contains(quest,QuestEngine.OfferedRightNowBy(giver,city));
            await Reply(pipe,giver,city,offer,accept);
            Assert.True(log.Active(quest));
            Assert.False(log.ObjectiveDone(first));
        }
        finally { Almanax.Clock=previous; Almanax.Reset(); Alignments.Set(Character,Alignments.Neutral,0); Clean(); }
    }
    private static async Task Reply(ClientPipe pipe,int npc,long map,int message,int reply)
    {
        pipe.Session.State.MapId=map; pipe.Session.State.OpenDialogueNpcId=npc;
        pipe.Session.State.OpenDialogueMapId=map; pipe.Session.State.OpenDialogueMessage=message;
        await NpcHandler.ReplyAsync(pipe.Session,new(reply));
    }
    private static FightInstance Fight(int monster,long map)
    {
        var fight=new FightInstance(Character,map,0);
        fight.AddPlayer(new Fighter{Id=Character,Level=20,MaxHP=250,CurrentHP=250});
        fight.AddMonster(new Fighter{Id=-1,MonsterId=monster,GradeIndex=0,IsMonster=true,MaxHP=100,CurrentHP=0,Level=20});
        return fight;
    }
    private static void Clean()
    {
        using var db=new SqliteConnection(DatabaseManager.WorldConnectionString); db.Open();
        using var cmd=db.CreateCommand(); cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c; DELETE FROM CharacterElements WHERE CharacterId=$c;";
        cmd.Parameters.AddWithValue("$c",Character);cmd.ExecuteNonQuery();
    }
}
