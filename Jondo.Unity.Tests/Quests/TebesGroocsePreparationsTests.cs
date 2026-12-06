using System;
using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Jondo.Unity.World.Quests;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.Quests;

[Collection(AlmanaxTests.AlmanaxClock)]
public sealed class TebesGroocsePreparationsTests
{
    private const long Character=8_900_102_620, Street=66061314, House=195298316;
    [Fact]
    public async Task Preparations_require_resources_payment_distinct_persistent_interactions_and_reports()
    {
        var old=Almanax.Clock;
        try
        {
            Almanax.Clock=()=>new DateTime(2026,12,16,12,0,0);
            DatabaseManager.EnsureProgressionTables(); Clean();
            QuestEngine.Load(); QuestEngine.ReloadContent(); Npcs.Initialize(); MapManager.Initialize();
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,Street);
            using var scope=SessionContext.Push(pipe.Session);
            pipe.Session.State.CharacterLevel=200;
            QuestEngine.LoadFrom(Character); var log=QuestEngine.Log!;
            Assert.False(log.CanStart(2053,out _)); log.Restore(2052,0,null,true);
            Assert.True(log.CanStart(2053,out _));
            await Reply(pipe,1416,Street,8699,40515); await Reply(pipe,1416,Street,33297,40514);
            Assert.True(log.Active(2053));
            await Reply(pipe,1233,88082199,8697,40453); await Reply(pipe,1233,88082199,33255,40452); await Reply(pipe,1233,88082199,33256,40449);
            Assert.True(log.ObjectiveDone(14755));
            pipe.Session.State.Kamas=999;
            await Reply(pipe,1298,54166322,7704,40441); await Reply(pipe,1298,54166322,33250,40443);
            Assert.False(log.ObjectiveDone(14756)); Assert.Equal(0,Equipment.HowMany(20433));
            pipe.Session.State.Kamas=2000;
            await Reply(pipe,1298,54166322,7704,40441); await Reply(pipe,1298,54166322,33250,40443);
            Assert.True(log.ObjectiveDone(14756)); Assert.Equal(1,Equipment.HowMany(20433)); Assert.Equal(1000L,pipe.Session.State.Kamas);
            int[] fireworks={6572,6587,6557,6542,12847};
            await Reply(pipe,1233,88082199,8697,40491); Assert.False(log.ObjectiveDone(14762));
            foreach(var item in fireworks) Add(item,5);
            await Reply(pipe,1233,88082199,8697,40491); Assert.True(log.ObjectiveDone(14762));
            Assert.All(fireworks,i=>Assert.Equal(0,Equipment.HowMany(i))); Assert.Equal(1,Equipment.HowMany(20432));
            await Reply(pipe,1416,Street,8699,40517); Assert.True(log.ObjectiveDone(14763));
            Assert.False(QuestClaims.ClientMayClaim(QuestEngine.Book!.Objective(14764),QuestEngine.Bindings.Of(14764)));
            Assert.True(await Click(pipe,House,516714)); Assert.False(log.ObjectiveDone(14764));
            QuestEngine.LoadFrom(Character); log=QuestEngine.Log!;
            Assert.False(await Click(pipe,House,516714)); Assert.Equal(1,Equipment.HowMany(20432));
            Assert.True(await Click(pipe,House,516715)); Assert.False(log.ObjectiveDone(14764));
            Assert.True(await Click(pipe,House,516717)); Assert.True(log.ObjectiveDone(14764)); Assert.Equal(0,Equipment.HowMany(20432));
            await Reply(pipe,1416,Street,8699,40520); Assert.True(log.Finished(2053));
            await Reply(pipe,1416,Street,33299,40518); await Reply(pipe,1416,Street,33301,40521); Assert.True(log.Active(2054));
            var leaves=QuestEngine.Bindings.Of(14770)!; Assert.True(leaves.AllElements); Assert.Equal(5,leaves.Elements.Count);
            Assert.False(QuestClaims.ClientMayClaim(QuestEngine.Book!.Objective(14770),leaves));
            var first=leaves.Elements[0]; Assert.True(await Click(pipe,first.MapId,first.ElementId)); Assert.Equal(1,Equipment.HowMany(20434));
            QuestEngine.LoadFrom(Character); log=QuestEngine.Log!;
            Assert.False(await Click(pipe,first.MapId,first.ElementId)); Assert.Equal(1,Equipment.HowMany(20434));
            foreach(var leaf in leaves.Elements.Skip(1)) Assert.True(await Click(pipe,leaf.MapId,leaf.ElementId));
            Assert.True(log.ObjectiveDone(14770)); Assert.Equal(5,Equipment.HowMany(20434));
            var ingredients=new (int item,int count)[]{(17152,20),(2331,10),(1975,5),(361,20),(538,40)};
            await Reply(pipe,1416,Street,8699,40525); Assert.False(log.ObjectiveDone(14771));
            foreach(var (item,count) in ingredients) Add(item,count);
            await Reply(pipe,1416,Street,8699,40525); Assert.True(log.ObjectiveDone(14771));
            Assert.All(ingredients,i=>Assert.Equal(0,Equipment.HowMany(i.item)));
            for(int i=20445;i<=20449;i++) Assert.Equal(1,Equipment.HowMany(i));
            foreach(var e in new[]{516723,516719,516720,516721}) Assert.True(await Click(pipe,House,e));
            Assert.False(log.ObjectiveDone(14772)); Assert.False(await Click(pipe,House,516723));
            Assert.True(await Click(pipe,House,516722)); Assert.True(log.ObjectiveDone(14772));
            for(int i=20445;i<=20449;i++) Assert.Equal(0,Equipment.HowMany(i));
            Assert.Equal(0,Equipment.HowMany(20434));
            await Reply(pipe,1416,Street,8699,40530); Assert.True(log.Finished(2054));
            await Reply(pipe,1416,Street,33309,40531); Assert.True(log.Active(2055));
        }
        finally { Almanax.Clock=old; Clean(); }
    }
    private static async Task<bool> Click(ClientPipe pipe,long map,int element)
    { pipe.Session.State.MapId=map; return await QuestEngine.OnInteractiveUsedAsync(pipe.Session,map,element); }
    private static async Task Reply(ClientPipe pipe,int npc,long map,int message,int reply)
    { pipe.Session.State.MapId=map; pipe.Session.State.OpenDialogueNpcId=npc; pipe.Session.State.OpenDialogueMapId=map; pipe.Session.State.OpenDialogueMessage=message; await NpcHandler.ReplyAsync(pipe.Session,new(reply)); }
    private static void Add(int template,int qty)
    { var uid=DatabaseManager.NextItemUid(); Assert.True(DatabaseManager.InsertCharacterItem(uid,Character,template,qty,Equipment.Bag,"")); Equipment.Add(uid,template,qty,Equipment.Bag,""); }
    private static void Clean()
    { using var db=new SqliteConnection(DatabaseManager.WorldConnectionString); db.Open(); using var cmd=db.CreateCommand(); cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c; DELETE FROM CharacterElements WHERE CharacterId=$c;"; cmd.Parameters.AddWithValue("$c",Character); cmd.ExecuteNonQuery(); }
}
