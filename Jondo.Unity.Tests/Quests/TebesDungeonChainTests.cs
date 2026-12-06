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
using Game=Jondo.Unity.Protocol.Game;

namespace Jondo.Unity.Tests.Quests;

[Collection(AlmanaxTests.AlmanaxClock)]
public sealed class TebesDungeonChainTests
{
    private const long Character=8_900_102_621;
    private static bool initialized;
    [Theory]
    [InlineData(2006,2005,1,4370,192413696,30445,36704,30437,36709,13800,0,0,0)]
    [InlineData(2003,896,88,1577,188743687,30455,36721,11439,36728,13803,0,0,0)]
    [InlineData(897,2003,34,1577,188743687,11449,12722,11439,12725,5529,0,0,0)]
    [InlineData(2504,897,138,1577,188743687,11454,12727,11439,75702,19226,0,0,0)]
    [InlineData(898,2504,32,1577,188743687,56080,75703,11439,12732,5532,0,0,0)]
    [InlineData(899,898,25,1577,188743687,11457,12734,11439,12739,5535,1578,12740,11463)]
    [InlineData(2505,899,9003,1578,99091977,11466,12744,11462,12747,19229,0,0,0)]
    [InlineData(904,2505,27,1578,99091977,11484,12770,11462,12775,5551,0,0,0)]
    [InlineData(905,904,52,1578,99091977,11489,12777,11462,12786,5554,0,0,0)]
    [InlineData(906,905,9013,1578,99091977,55946,75480,11462,75487,5561,0,0,0)]
    [InlineData(2506,906,116,1578,99091977,55959,75484,11462,75483,19233,0,0,0)]
    [InlineData(907,2506,39,1578,99091977,55952,75492,11462,75494,5564,1579,12787,11496)]
    [InlineData(908,907,35,1579,73400321,11500,12792,11495,12810,5567,0,0,0)]
    [InlineData(909,908,100,1579,73400321,11514,12812,11495,12817,5570,0,0,0)]
    [InlineData(1431,909,17,1579,73400321,16358,19453,11495,75497,7942,0,0,0)]
    [InlineData(2507,1431,91,1579,73400321,55966,75504,11495,75506,19236,0,0,0)]
    [InlineData(2508,2507,105,1579,73400321,55970,75507,11495,19459,19239,1580,19463,16363)]
    [InlineData(2509,2508,89,1580,154131,16364,19464,11519,75529,19243,0,0,0)]
    [InlineData(2510,2509,115,1580,154131,55983,75518,11519,75513,19246,0,0,0)]
    [InlineData(1432,2510,72,1580,154131,16366,19460,11519,12818,7945,0,0,0)]
    [InlineData(910,1432,92,1580,154131,11521,12820,11519,12825,5574,0,0,0)]
    [InlineData(911,910,41,1580,154131,11526,12827,11519,12832,5577,0,0,0)]
    [InlineData(912,911,49,1580,154131,11531,12834,11519,12839,5580,1581,12847,11542)]
    [InlineData(913,912,51,1581,90704898,11543,12849,11541,75647,5583,0,0,0)]
    [InlineData(914,913,44,1581,90704898,56050,75648,11541,12854,5587,0,0,0)]
    [InlineData(915,914,28,1581,90704898,11548,12856,11541,12861,5590,0,0,0)]
    [InlineData(916,915,22,1581,90704898,11553,12863,11541,19561,5593,0,0,0)]
    [InlineData(917,916,73,1581,90704898,16427,19557,11541,19569,7988,0,0,0)]
    [InlineData(918,917,31,1581,90704898,16433,19566,11541,19573,7990,1577,19556,16424)]
    public async Task Quest_requires_native_offer_boss_victory_exit_report_and_persists(
        int id,int prereq,int dungeonId,int npc,long map,int offer,int accept,int reportLine,int report,int reportObjective,
        int handoffNpc,int handoffReply,int handoffLine)
    {
        DatabaseManager.EnsureProgressionTables(); Clean();
        try
        {
            if(!initialized)
            {
                MapManager.Initialize(); DungeonManager.Initialize(); Npcs.Initialize();
                initialized=true;
            }
            QuestEngine.Load(); QuestEngine.ReloadContent();
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,map);
            using var scope=SessionContext.Push(pipe.Session);
            pipe.Session.State.CharacterLevel=200;
            QuestEngine.LoadFrom(Character);
            var log=QuestEngine.Log!;
            Assert.False(log.CanStart(id,out _));
            var previous=QuestEngine.Book!.Of(prereq)!;
            log.Restore(prereq,previous.Steps.Last().Id,null,true);
            Assert.True(log.CanStart(id,out _),$"Quest {id} prerequisite {prereq}");
            Assert.Contains(id,QuestEngine.OfferedRightNowBy(npc,map));
            if(id is 906 or 907 or 2508)
            {
                var giver=Assert.Single(QuestEngine.Book.Of(id)!.Givers);
                Assert.Equal(npc,giver.NpcId); Assert.Equal(map,giver.MapId);
            }
            await Talk(pipe,npc,map);
            Assert.Equal((long)offer,(long)pipe.Session.State.OpenDialogueMessage);
            await NpcHandler.ReplyAsync(pipe.Session,new(accept));
            Assert.True(log.Active(id));
            var step=Assert.Single(QuestEngine.Book.Of(id)!.Steps);
            var expectedItems=step.Rewards.Where(r=>r.For(200)).SelectMany(r=>r.Items).GroupBy(i=>i.Item).Select(g=>(Item:g.Key,Count:g.Sum(x=>x.Count),Before:Equipment.HowMany(g.Key))).ToArray();
            var combat=step.Objectives.Where(o=>o.MonsterId!=0||QuestEngine.Bindings.Of(o.Id)?.Kind==QuestBindingKind.Beat).ToArray();
            Assert.NotEmpty(combat);
            var dungeon=DungeonManager.Get(dungeonId)!;
            Assert.NotNull(dungeon);
            var bossMap=dungeon.LastRoom;
            Assert.NotEqual(0L,bossMap);
            Assert.True(DungeonManager.IsRoom(bossMap));
            var monsters=id==2505?new[]{1184}:combat.Select(o=>o.MonsterId).ToArray();
            Assert.All(monsters,m=>Assert.True(m>0));
            var discover=step.Objectives.FirstOrDefault(o=>o.TypeId==4||QuestEngine.Bindings.Of(o.Id)?.Kind==QuestBindingKind.Enter);
            long exit=discover==null?0:QuestEngine.Bindings.Of(discover.Id)?.MapId??discover.MapId;
            await Talk(pipe,npc,map);
            await NpcHandler.ReplyAsync(pipe.Session,new(report));
            Assert.False(log.ObjectiveDone(reportObjective));
            if(exit!=0)
            {
                await Enter(pipe,exit);
                Assert.False(log.ObjectiveDone(discover!.Id));
            }
            await QuestWatcher.FightEndedAsync(pipe.Session,Fight(bossMap,monsters,false),false);
            Assert.All(combat,o=>Assert.False(log.ObjectiveDone(o.Id)));
            await QuestWatcher.FightEndedAsync(pipe.Session,Fight(bossMap,monsters,true),true);
            Assert.All(combat,o=>Assert.False(log.ObjectiveDone(o.Id)));
            await QuestWatcher.FightEndedAsync(pipe.Session,Fight(bossMap,monsters,false),true);
            Assert.All(combat,o=>Assert.True(log.ObjectiveDone(o.Id),$"Quest {id}: boss objective {o.Id}, map {bossMap}"));
            if(exit!=0)
            {
                Assert.Equal(exit,DungeonHandler.AfterAWinIn(bossMap).Map);
                await Enter(pipe,exit);
                Assert.True(log.ObjectiveDone(discover!.Id));
            }
            Assert.False(log.Finished(id));
            await Talk(pipe,npc,map);
            Assert.Equal((long)reportLine,(long)pipe.Session.State.OpenDialogueMessage);
            await NpcHandler.ReplyAsync(pipe.Session,new(report));
            Assert.True(log.ObjectiveDone(reportObjective));
            if(handoffNpc!=0)
            {
                Assert.False(log.Finished(id));
                var target=handoffNpc switch {1577=>188743687L,1578=>99091977L,1579=>73400321L,1580=>154131L,1581=>90704898L,_=>throw new Exception("Unexpected NPC")};
                await Talk(pipe,handoffNpc,target);
                await NpcHandler.ReplyAsync(pipe.Session,new(handoffReply));
                Assert.Equal((long)handoffLine,(long)pipe.Session.State.OpenDialogueMessage);
            }
            Assert.True(log.Finished(id),$"Quest {id} final report");
            foreach(var item in expectedItems) Assert.Equal(item.Before+item.Count,Equipment.HowMany(item.Item));
            Assert.DoesNotContain(id,QuestEngine.OfferedRightNowBy(npc,map));
            QuestEngine.LoadFrom(Character);
            Assert.True(QuestEngine.Log!.Finished(id));
        }
        finally { Clean(); }
    }
    private static FightInstance Fight(long map,int[] monsters,bool soul)
    {
        var f=new FightInstance(Character,map,0){SoulStoneFight=soul};
        f.AddPlayer(new Fighter{Id=Character,Level=200,MaxHP=100000,CurrentHP=100000});
        int i=0;
        foreach(var m in monsters) f.AddMonster(new Fighter{Id=--i,MonsterId=m,GradeIndex=1,IsMonster=true,MaxHP=1000,CurrentHP=0,Level=100});
        return f;
    }
    private static async Task Talk(ClientPipe pipe,int npc,long map)
    {
        pipe.Session.State.MapId=map;
        var spawn=Assert.Single(Npcs.OnMap(map),n=>n.NpcId==npc);
        await NpcHandler.InteractAsync(pipe.Session,new Game.NpcGenericActionRequest(Npcs.Talk,map,(int)spawn.ContextualId));
    }
    private static async Task Enter(ClientPipe pipe,long map)
    {
        pipe.Session.State.MapId=map;
        await QuestEngine.OnMapEnteredAsync(pipe.Session,map,0);
    }
    private static void Clean()
    {
        using var db=new SqliteConnection(DatabaseManager.WorldConnectionString);db.Open();
        using var cmd=db.CreateCommand();
        cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c; DELETE FROM CharacterElements WHERE CharacterId=$c;";
        cmd.Parameters.AddWithValue("$c",Character);cmd.ExecuteNonQuery();
    }
}
