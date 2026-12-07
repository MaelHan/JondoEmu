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
using QuestEngine = Jondo.Unity.Server.Managers.Quests;
using Game = Jondo.Unity.Protocol.Game;

namespace Jondo.Unity.Tests.Quests;

[Collection(AlmanaxTests.AlmanaxClock)]
public sealed class TebesOcreAmberTests
{
    const long Character = 8_900_244_404;
    const int Quest = 2444, Step = 3100, Egg = 26368, Amber = 26369;
    const long BossMap = 149165056, Clearing = 221249536;
    const int AmberTaken = -2444003, BirdsDefeated = -2444002;

    [Fact]
    public async Task Queen_Nyee_native_loot_awards_exactly_one_black_egg()
    {
        DatabaseManager.EnsureProgressionTables(); Clean();
        QuestEngine.Load(); QuestEngine.ReloadContent(); MapManager.Initialize(); DungeonManager.Initialize();
        try
        {
            await using var p = await ClientPipe.OpenAsync(Character, Character, BossMap);
            using var scope = SessionContext.Push(p.Session);
            p.Session.State.CharacterLevel = 200;
            QuestEngine.LoadFrom(Character);
            var log = QuestEngine.Log!;
            log.Restore(Quest, Step, "18475,18476,18477", finished: false);
            var drop = Assert.Single(DatabaseManager.GetMonsterDrops(3996, 0), d => d.ObjectId == Egg);
            Assert.Equal(100d, drop.PercentDrop);
            var f = new FightInstance(Character, BossMap, 0);
            f.AddPlayer(new Fighter { Id=Character, Level=200, MaxHP=1000, CurrentHP=1000 });
            f.AddMonster(new Fighter { Id=-1, MonsterId=3996, IsMonster=true, GradeIndex=0, Level=90, MaxHP=100, CurrentHP=0 });
            Assert.True(FightHandler.SeLoLleva(f, drop.ReceiverCriterion, _ => 0, 3996));
            Assert.False(FightHandler.SeLoLleva(f, drop.ReceiverCriterion, i => i == Egg ? 1 : 0, 3996));
            Assert.True(await FightHandler.CheckFightOverAsync(p.ToClient, f));
            Assert.True(log.ObjectiveDone(18478));
            Assert.Equal(1, Equipment.HowMany(Egg));
            await QuestEngine.OnGatheredAsync(p.Session, Egg, BossMap);
            Assert.Equal(1, Equipment.HowMany(Egg));
        }
        finally { Clean(); }
    }

    [Fact]
    public async Task Black_egg_objective_requires_actual_loot_on_its_map_and_prior_negotiation()
    {
        DatabaseManager.EnsureProgressionTables(); Clean();
        QuestEngine.Load(); QuestEngine.ReloadContent(); MapManager.Initialize();
        try
        {
            await using var p = await ClientPipe.OpenAsync(Character, Character, BossMap);
            using var scope = SessionContext.Push(p.Session);
            p.Session.State.CharacterLevel = 200;
            QuestEngine.LoadFrom(Character);
            var log = QuestEngine.Log!;
            log.Restore(Quest, Step, "18475,18476", finished: false);
            await QuestEngine.OnGatheredAsync(p.Session, Egg, BossMap);
            Assert.False(log.ObjectiveDone(18478));
            Add(Egg, 1);
            await QuestEngine.OnGatheredAsync(p.Session, Egg, BossMap);
            Assert.False(log.ObjectiveDone(18478));
            log.Run(Quest)!.Done.Add(18477);
            await QuestEngine.OnGatheredAsync(p.Session, Egg, Clearing);
            Assert.False(log.ObjectiveDone(18478));
            await QuestEngine.OnGatheredAsync(p.Session, Egg, BossMap);
            Assert.True(log.ObjectiveDone(18478));
            Assert.Equal(1, Equipment.HowMany(Egg));
        }
        finally { Clean(); }
    }

    [Fact]
    public async Task Ancestral_amber_is_taken_once_and_returned_only_after_the_birds()
    {
        DatabaseManager.EnsureProgressionTables(); Clean();
        QuestEngine.Load(); QuestEngine.ReloadContent(); Npcs.Initialize(); MapManager.Initialize();
        try
        {
            await using var p = await ClientPipe.OpenAsync(Character, Character, Clearing);
            using var scope = SessionContext.Push(p.Session);
            p.Session.State.CharacterLevel = 200;
            QuestEngine.LoadFrom(Character);
            var log = QuestEngine.Log!;
            log.Restore(Quest, Step, "18475,18476,18477,18478,18479", finished: false);
            // The test fixture represents the workshop's actual crafted output.
            Add(Amber, 1);
            p.Session.State.Workshop = new WorkshopHandler.Bench();
            p.Session.State.Workshop.Made.Add(Amber, 1);
            await WorkshopHandler.CloseAsync(p.Session);
            Assert.True(log.ObjectiveDone(18578));
            await Open(p, 50643);
            await Reply(p, 67889);
            Assert.True(log.ObjectiveDone(18481));
            Assert.Equal(1, Equipment.HowMany(Amber));
            // Closing the window here must not skip the confiscation.
            await NpcHandler.CloseAsync(p.Session);
            await Open(p, 50644);
            await Reply(p, 67887);
            Assert.Equal(0, Equipment.HowMany(Amber));
            Assert.Contains(AmberTaken, p.Session.State.ElementsUsed);
            await NpcHandler.CloseAsync(p.Session);
            await Open(p, 50646);
            Assert.Contains(67890L, p.Session.State.LastNpcReplies);
            Assert.DoesNotContain(67875L, p.Session.State.LastNpcReplies);
            // Isolated fixture for the server's post-victory mark; no live character is changed.
            p.Session.State.ElementsUsed.Add(BirdsDefeated);
            await NpcHandler.CloseAsync(p.Session);
            await Open(p, 50635);
            await Reply(p, 67879);
            Assert.True(log.ObjectiveDone(18482));
            await Reply(p, 67878);
            await Reply(p, 67875);
            Assert.True(log.ObjectiveDone(18483));
            Assert.Equal(1, Equipment.HowMany(Amber));
            await NpcHandler.CloseAsync(p.Session);
            await Open(p, 50637);
            Assert.DoesNotContain(67875L, p.Session.State.LastNpcReplies);
            Assert.Equal(1, Equipment.HowMany(Amber));
        }
        finally { Clean(); }
    }

    static async Task Open(ClientPipe p, long message)
    {
        var npc = Assert.Single(Npcs.OnMap(Clearing), n => n.NpcId == 2863);
        await NpcHandler.InteractAsync(p.Session, new Game.NpcGenericActionRequest(Npcs.Talk, Clearing, (int)npc.ContextualId));
        Assert.Equal(message, p.Session.State.OpenDialogueMessage);
    }

    static async Task Reply(ClientPipe p, int reply)
    {
        Assert.Contains((long)reply, p.Session.State.LastNpcReplies);
        await NpcHandler.ReplyAsync(p.Session, new(reply));
    }

    static void Add(int template, int quantity)
    {
        long uid = DatabaseManager.NextItemUid();
        Assert.True(DatabaseManager.InsertCharacterItem(uid, Character, template, quantity, Equipment.Bag, ""));
        Equipment.Add(uid, template, quantity, Equipment.Bag, "");
    }

    static void Clean()
    {
        using var db = new SqliteConnection(DatabaseManager.WorldConnectionString); db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c; DELETE FROM CharacterElements WHERE CharacterId=$c;";
        cmd.Parameters.AddWithValue("$c", Character); cmd.ExecuteNonQuery();
    }
}
