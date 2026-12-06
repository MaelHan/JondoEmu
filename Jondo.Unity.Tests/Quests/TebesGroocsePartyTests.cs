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
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.Quests;

[Collection(AlmanaxTests.AlmanaxClock)]
public sealed class TebesGroocsePartyTests
{
    private const long Character = 8_900_102_619, Party = 195299340, Street = 66061314;
    private const int Quest = 2055;
    private static readonly (int npc, int line, int normal, int last)[] Guests =
    {
        (4759,33314,40660,40662),(4760,33315,40684,40686),(4761,33316,40656,40658),
        (4762,33317,40676,40678),(4763,33318,40672,40674),(4764,33319,40680,40682),
        (4765,33320,40653,40655),(4766,33321,40664,40665),(4767,33322,40668,40670)
    };

    [Fact]
    public async Task Party_requires_invitations_victory_nine_distinct_gifts_and_final_return()
    {
        var old = Almanax.Clock;
        try
        {
            Almanax.Clock = () => new DateTime(2026,12,16,12,0,0);
            DatabaseManager.EnsureProgressionTables(); Clean();
            QuestEngine.Load(); QuestEngine.ReloadContent(); Npcs.Initialize(); NpcFights.Forget();
            await using var pipe = await ClientPipe.OpenAsync(Character, Character, Street);
            using var scope = SessionContext.Push(pipe.Session);
            pipe.Session.State.CharacterLevel = 200;
            QuestEngine.LoadFrom(Character);
            var log = QuestEngine.Log!;
            Assert.False(log.CanStart(Quest,out _));
            log.Restore(2054,0,null,true); // Isolated fixture only: never alters a live player's prerequisites.
            Almanax.Clock = () => new DateTime(2026,6,16,12,0,0);
            Assert.False(log.CanStart(Quest,out _));
            Almanax.Clock = () => new DateTime(2026,12,16,12,0,0);
            Assert.True(log.CanStart(Quest,out _));
            Assert.Contains(Quest,QuestEngine.OfferedRightNowBy(1416,Street));
            await Reply(pipe,1416,Street,8699,40532);
            await Reply(pipe,1416,Street,33311,40533);
            Assert.True(log.Active(Quest));
            Assert.False(QuestClaims.ClientMayClaim(QuestEngine.Book!.Objective(14779),QuestEngine.Bindings.Of(14779)));
            Assert.False(QuestClaims.ClientMayClaim(QuestEngine.Book!.Objective(14787),QuestEngine.Bindings.Of(14787)));
            Assert.DoesNotContain(Npcs.OnMap(Party),n=>n.NpcId==4734);
            await Reply(pipe,1416,Street,33312,40535);
            Assert.False(log.ObjectiveDone(14777));
            await Reply(pipe,1415,85986816,8698,40410);
            await Reply(pipe,1415,85986816,33223,40409);
            await Reply(pipe,1415,85986816,33224,40408);
            Assert.True(log.ObjectiveDone(14774));
            await Reply(pipe,1418,66061824,8706,40414);
            await Reply(pipe,1418,66061824,33226,40413);
            await Reply(pipe,1418,66061824,33227,40412);
            Assert.True(log.ObjectiveDone(14775));
            await Reply(pipe,1522,85986816,10442,40417);
            await Reply(pipe,1522,85986816,33228,40416);
            await Reply(pipe,1522,85986816,33229,40415);
            Assert.True(log.ObjectiveDone(14776));
            await Reply(pipe,1416,Street,33312,40535);
            Assert.True(log.ObjectiveDone(14777));
            Assert.Contains(Npcs.OnMap(Street),n=>n.NpcId==4733);
            await Reply(pipe,4733,Street,33247,40440);
            await Reply(pipe,4733,Street,33249,40439);
            Assert.True(log.ObjectiveDone(14778));
            pipe.Session.State.MapId=Party;
            await QuestEngine.OnMapEnteredAsync(pipe.Session,Party,320);
            Assert.True(log.ObjectiveDone(14779));
            Assert.Contains(Npcs.OnMap(Party),n=>n.NpcId==4734);
            Assert.Equal(9,Npcs.OnMap(Party).Count(n=>Guests.Any(g=>g.npc==n.NpcId)));
            await Reply(pipe,4734,Party,33220,40405);
            Assert.True(log.ObjectiveDone(14780));
            Assert.NotNull(NpcFights.For(4734,Party,40404));
            var fight=new FightInstance(Character,Party,0);
            fight.AddPlayer(new Fighter{Id=Character,Level=200,MaxHP=1000,CurrentHP=1000});
            fight.AddMonster(new Fighter{Id=-1,MonsterId=5483,GradeIndex=2,IsMonster=true,MaxHP=3800,CurrentHP=0,Level=150});
            await QuestWatcher.FightEndedAsync(pipe.Session,fight,false);
            Assert.False(log.ObjectiveDone(14781));
            await QuestWatcher.FightEndedAsync(pipe.Session,fight,true);
            Assert.True(log.ObjectiveDone(14781));
            Assert.Null(NpcFights.For(4734,Party,40404));
            await Reply(pipe,4768,Party,33324,40537);
            await Reply(pipe,4768,Party,33325,40538);
            Assert.True(log.ObjectiveDone(14782));
            Assert.Equal(9,Equipment.HowMany(20694));
            // Early or duplicate gift selection must not consume or advance.
            await Reply(pipe,Guests[0].npc,Party,Guests[0].line,Guests[0].last);
            Assert.False(log.ObjectiveDone(14787)); Assert.Equal(9,Equipment.HowMany(20694));
            for(int i=0;i<8;i++)
            {
                var g=Guests[i];
                await Reply(pipe,g.npc,Party,g.line,g.normal);
                Assert.Equal(8-i,Equipment.HowMany(20694));
                Assert.False(log.ObjectiveDone(14787));
                await Reply(pipe,g.npc,Party,g.line,g.normal);
                Assert.Equal(8-i,Equipment.HowMany(20694));
            }
            var ninth=Guests[8];
            await Reply(pipe,ninth.npc,Party,ninth.line,ninth.last);
            Assert.True(log.ObjectiveDone(14787));
            Assert.Equal(0,Equipment.HowMany(20694)); Assert.Equal(1,Equipment.HowMany(20695));
            Assert.False(log.Finished(Quest));
            await Reply(pipe,4768,Party,33446,40689);
            await Reply(pipe,4768,Party,33447,40688);
            await Reply(pipe,4768,Party,33448,40687);
            Assert.True(log.Finished(Quest)); Assert.Equal(0,Equipment.HowMany(20695));
            Assert.Equal(1,Equipment.HowMany(20699)); Assert.Equal(1,Equipment.HowMany(27736));
            Assert.Equal(9,pipe.Session.State.ElementsUsed.Count(m=>m>=-2055009&&m<=-2055001));
        }
        finally { Almanax.Clock=old; Clean(); }
    }

    [Fact]
    public void Party_door_and_four_old_objective_maps_are_backed_by_native_data()
    {
        var book=new QuestCatalogue(); Assert.True(book.Ready);
        Assert.Equal(Party,book.Objective(14780)!.MapId); Assert.Equal(Party,book.Objective(14781)!.MapId);
        Assert.Equal(179307011L,book.Objective(13444)!.MapId);
        Assert.Equal(167379464L,book.Objective(10043)!.MapId);
        MapManager.Initialize(); TeleportManager.Initialize();
        Assert.True(TeleportManager.TryGet(66061827,516706,out var route));
        Assert.Equal(195298316L,route.DestinationMapId); Assert.Equal(Party,route.InsteadMapId);
        Assert.NotNull(MapManager.GetMapInfo(Party));
    }

    private static async Task Reply(ClientPipe pipe,int npc,long map,int message,int reply)
    {
        pipe.Session.State.MapId=map; pipe.Session.State.OpenDialogueNpcId=npc;
        pipe.Session.State.OpenDialogueMapId=map; pipe.Session.State.OpenDialogueMessage=message;
        await NpcHandler.ReplyAsync(pipe.Session,new(reply));
    }
    private static void Clean()
    {
        using var db=new SqliteConnection(DatabaseManager.WorldConnectionString); db.Open();
        using var cmd=db.CreateCommand(); cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c; DELETE FROM CharacterElements WHERE CharacterId=$c;";
        cmd.Parameters.AddWithValue("$c",Character); cmd.ExecuteNonQuery();
    }
}
