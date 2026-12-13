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
using Jondo.Unity.World.Quests;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;
using Game = Jondo.Unity.Protocol.Game;

namespace Jondo.Unity.Tests.Quests;

[CollectionDefinition("PtsQuestNormalization", DisableParallelization = true)]
public sealed class PtsQuestNormalizationCollection { }

/// <summary>
/// Production handlers on isolated fixture characters. These are server regressions,
/// not a claim that the imported quest chains have been replayed in the client.
/// </summary>
[Collection("PtsQuestNormalization")]
public sealed class PtsQuestNormalizationFlowTests
{
    [Theory]
    [InlineData(0, 1321, 7376, 1999, 108922368L, 14883L, 17444, 14210)]
    [InlineData(1, 1319, 7270, 2031, 110892036L, 14710L, 17247, 14177)]
    [InlineData(2, 596, 4171, 1374, 54174025L, 8318L, 8416, 11846)]
    [InlineData(3, 596, 4201, 1372, 54171975L, 8314L, 8432, 11852)]
    [InlineData(4, 596, 4206, 1390, 60032516L, 8416L, 8437, 11851)]
    [InlineData(5, 678, 4184, 1379, 57279745L, 8374L, 8424, 11848)]
    [InlineData(6, 678, 4197, 1378, 57279745L, 8429L, 8427, 11849)]
    public async Task Frigost_native_handovers_require_the_item_spend_once_and_preserve_surplus(
        int scenario, int quest, int objective, int npc, long map, long line, int reply, int item)
    {
        long character = 8_906_347_100 + scenario;
        Initialize(character);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(character, character, map);
            using var scope = SessionContext.Push(pipe.Session);
            var log = Load(pipe.Session, character);
            RestoreBefore(log, quest, objective);
            var native = QuestEngine.Book!.Objective(objective)!;
            Assert.Equal(QuestCatalogue.BringItems, native.TypeId);
            Assert.Equal(item, native.ItemId);
            Assert.Equal(1, native.ItemCount);

            // A stale client reply cannot hand in an absent item.
            await Choose(pipe.Session, npc, map, line, reply);
            Assert.False(log.ObjectiveDone(objective));
            Assert.Equal(0, Equipment.HowMany(item));

            Assert.True(await QuestFollowers.GiveAsync(pipe.ToClient, item, 2));
            await Choose(pipe.Session, npc, map, line, reply);
            Assert.True(log.ObjectiveDone(objective));
            Assert.Equal(1, Equipment.HowMany(item));

            // The old dialogue takes plus binding spends consumed twice. Repeating
            // the actual handler must neither consume the spare nor pay again.
            long experience = pipe.Session.State.Experience, kamas = pipe.Session.State.Kamas;
            await Choose(pipe.Session, npc, map, line, reply);
            Assert.True(log.ObjectiveDone(objective));
            Assert.Equal(1, Equipment.HowMany(item));
            Assert.Equal(experience, pipe.Session.State.Experience);
            Assert.Equal(kamas, pipe.Session.State.Kamas);
            QuestEngine.LoadFrom(character);
            Assert.True(QuestEngine.Log!.ObjectiveDone(objective));
        }
        finally { Clean(character); }
    }

    [Theory]
    [InlineData(0, 2160, 18093, 6000, 204998144L, 45903L, 60903, 7112)]
    [InlineData(1, 2162, 16848, 5557, 207618058L, 43012L, 56055, 23587)]
    public async Task Pandala_show_item_replies_keep_the_item_and_cannot_repeat_the_objective(
        int scenario, int quest, int objective, int npc, long map, long line, int reply, int item)
    {
        long character = 8_906_347_120 + scenario;
        Initialize(character);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(character, character, map);
            using var scope = SessionContext.Push(pipe.Session);
            var log = Load(pipe.Session, character);
            RestoreBefore(log, quest, objective);
            Assert.Equal(QuestCatalogue.ShowItems, QuestEngine.Book!.Objective(objective)!.TypeId);
            await Choose(pipe.Session, npc, map, line, reply);
            Assert.False(log.ObjectiveDone(objective));

            Assert.True(await QuestFollowers.GiveAsync(pipe.ToClient, item, 1));
            await Choose(pipe.Session, npc, map, line, reply);
            Assert.True(log.ObjectiveDone(objective));
            Assert.Equal(1, Equipment.HowMany(item));
            string after = QuestLog.Pack(log.Run(quest)!);
            await Choose(pipe.Session, npc, map, line, reply);
            Assert.Equal(after, QuestLog.Pack(log.Run(quest)!));
            Assert.Equal(1, Equipment.HowMany(item));
        }
        finally { Clean(character); }
    }

    [Fact]
    public async Task Counts_watch_exchange_needs_the_boss_and_watch_then_exchanges_exactly_once()
    {
        const long character = 8_906_347_130, map = 112204547;
        Initialize(character);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(character, character, map);
            using var scope = SessionContext.Push(pipe.Session);
            var log = Load(pipe.Session, character);
            RestoreBefore(log, 1327, 7464);
            await Choose(pipe.Session, 2047, map, 14959, 17545);
            Assert.False(log.ObjectiveDone(7464));
            Assert.Equal(0, Equipment.HowMany(14240));

            Assert.True(await QuestFollowers.GiveAsync(pipe.ToClient, 14018, 2));
            RestoreBefore(log, 1327, 7464, omit: 7497);
            await Choose(pipe.Session, 2047, map, 14959, 17545);
            Assert.False(log.ObjectiveDone(7464));
            Assert.Equal(2, Equipment.HowMany(14018));
            Assert.Equal(0, Equipment.HowMany(14240));

            RestoreBefore(log, 1327, 7464);
            await QuestEngine.OnTalkingToAsync(pipe.Session, 2047);
            Assert.False(log.ObjectiveDone(7464));
            Assert.Equal(2, Equipment.HowMany(14018));
            await Choose(pipe.Session, 2047, map, 14959, 17545);
            Assert.True(log.ObjectiveDone(7464));
            Assert.Equal(1, Equipment.HowMany(14018));
            Assert.Equal(1, Equipment.HowMany(14240));
            Assert.False(log.ObjectiveDone(7465));
            Assert.False(log.Finished(1327));

            string after = QuestLog.Pack(log.Run(1327)!);
            await Choose(pipe.Session, 2047, map, 14959, 17545);
            Assert.Equal(after, QuestLog.Pack(log.Run(1327)!));
            Assert.Equal(1, Equipment.HowMany(14018));
            Assert.Equal(1, Equipment.HowMany(14240));
            QuestEngine.LoadFrom(character);
            Assert.True(QuestEngine.Log!.ObjectiveDone(7464));
        }
        finally { Clean(character); }
    }

    [Fact]
    public async Task Explosion_encounter_needs_the_instruction_and_three_Kanimates_in_one_won_fight()
    {
        const long character = 8_906_347_140, map = 109316098;
        Initialize(character);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(character, character, map);
            using var scope = SessionContext.Push(pipe.Session);
            var log = Load(pipe.Session, character);
            var native = QuestEngine.Book!.Objective(7290)!;
            Assert.Equal(QuestCatalogue.BeatInOneFight, native.TypeId);
            Assert.Equal(3425, native.MonsterId);
            Assert.Equal(3, native.Needed);

            RestoreBefore(log, 1320, 7290, omit: 7289);
            Assert.Null(NpcFights.For(2033, map, 17267));
            await QuestWatcher.FightEndedAsync(pipe.Session, Fight(character, map, 3425, 3425, 3425), won: true);
            Assert.False(log.ObjectiveDone(7290));

            RestoreBefore(log, 1320, 7290);
            Assert.Null(NpcFights.For(2033, map + 1, 17267));
            var encounter = NpcFights.For(2033, map, 17267);
            Assert.NotNull(encounter);
            Assert.Equal(map, encounter!.MapId);
            Assert.Equal(new[] { 3425, 3425, 3425 }, encounter.Monsters.Select(m => m.Monster));
            Assert.All(encounter.Monsters, monster => Assert.Equal(0, monster.Grade));

            await QuestWatcher.FightEndedAsync(pipe.Session, Fight(character, map, 3425), won: true);
            Assert.False(log.ObjectiveDone(7290));
            await QuestWatcher.FightEndedAsync(pipe.Session, Fight(character, map, 3425, 3425), won: true);
            Assert.False(log.ObjectiveDone(7290)); // Counts cannot accumulate between fights.
            await QuestWatcher.FightEndedAsync(pipe.Session, Fight(character, map, 3425, 3426, 3427), won: true);
            Assert.False(log.ObjectiveDone(7290)); // The superseded mixed encounter is insufficient.
            await QuestWatcher.FightEndedAsync(pipe.Session, Fight(character, map, 3425, 3425, 3425), won: false);
            Assert.False(log.ObjectiveDone(7290));
            await QuestWatcher.FightEndedAsync(pipe.Session, Fight(character, map, 3425, 3425, 3425), won: true);
            Assert.True(log.ObjectiveDone(7290));
            Assert.False(log.ObjectiveDone(7291));
            Assert.Null(NpcFights.For(2033, map, 17267));

            string after = QuestLog.Pack(log.Run(1320)!);
            await QuestWatcher.FightEndedAsync(pipe.Session, Fight(character, map, 3425, 3425, 3425), won: true);
            Assert.Equal(after, QuestLog.Pack(log.Run(1320)!));
            QuestEngine.LoadFrom(character);
            Assert.True(QuestEngine.Log!.ObjectiveDone(7290));
        }
        finally { Clean(character); }
    }

    [Fact]
    public async Task Willys_clue_waits_for_Albert_and_only_then_opens_the_Maya_rescue_step()
    {
        const long character = 8_906_347_150, willyMap = 62129672, rescueMap = 62132994;
        Initialize(character);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(character, character, willyMap);
            using var scope = SessionContext.Push(pipe.Session);
            var log = Load(pipe.Session, character);
            RestoreBefore(log, 598, 4457, omit: 4456);
            await Choose(pipe.Session, 1394, willyMap, 8459, 8698);
            Assert.False(log.ObjectiveDone(4457));
            pipe.Session.State.MapId = rescueMap;
            await QuestEngine.OnMapEnteredAsync(pipe.Session, rescueMap, 0);
            Assert.False(log.ObjectiveDone(4458));

            RestoreBefore(log, 598, 4457);
            pipe.Session.State.MapId = willyMap;
            await Choose(pipe.Session, 1394, willyMap, 8459, 8698);
            Assert.True(log.ObjectiveDone(4457));
            Assert.False(log.ObjectiveDone(4458));
            pipe.Session.State.MapId = rescueMap;
            await QuestEngine.OnMapEnteredAsync(pipe.Session, rescueMap, 0);
            Assert.True(log.ObjectiveDone(4458));
            Assert.Equal(1289, log.Run(598)!.StepId);
            Assert.False(log.ObjectiveDone(4459));
            Assert.False(log.ObjectiveDone(5244));
            Assert.False(log.Finished(598));
        }
        finally { Clean(character); }
    }

    [Theory]
    [InlineData(0, 3935, 3934, 54170912L, 8035L, 8033, 0)]
    [InlineData(1, 3935, 3934, 54170408L, 8035L, 8033, 0)]
    [InlineData(2, 3944, 3943, 54170912L, 8042L, 8040, 11409)]
    [InlineData(3, 3944, 3943, 54170408L, 8042L, 8040, 11409)]
    public async Task Frigost_conversation_remains_reachable_on_both_maps_without_early_or_repeat_rewards(
        int scenario, int objective, int prerequisite, long map, long line, int reply, int gift)
    {
        long character = 8_906_347_160 + scenario;
        Initialize(character);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(character, character, map);
            using var scope = SessionContext.Push(pipe.Session);
            var log = Load(pipe.Session, character);
            RestoreBefore(log, 634, objective, omit: prerequisite);
            await Choose(pipe.Session, 1351, map, line, reply);
            Assert.False(log.ObjectiveDone(objective));
            if (gift != 0) Assert.Equal(0, Equipment.HowMany(gift));

            RestoreBefore(log, 634, objective);
            await QuestEngine.OnTalkingToAsync(pipe.Session, 1351);
            Assert.False(log.ObjectiveDone(objective));
            await Choose(pipe.Session, 1351, map, line, reply);
            Assert.True(log.ObjectiveDone(objective));
            if (gift != 0) Assert.Equal(1, Equipment.HowMany(gift));
            string after = QuestLog.Pack(log.Run(634)!);
            await Choose(pipe.Session, 1351, map, line, reply);
            Assert.Equal(after, QuestLog.Pack(log.Run(634)!));
            if (gift != 0) Assert.Equal(1, Equipment.HowMany(gift));
            Assert.False(log.Finished(634));
        }
        finally { Clean(character); }
    }

    [Fact]
    public async Task Pandala_arrival_needs_the_native_map_relic_and_previous_objective()
    {
        const long character = 8_906_347_170, map = 209456136, formerWrongMap = 209457160;
        Initialize(character);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(character, character, map);
            using var scope = SessionContext.Push(pipe.Session);
            var log = Load(pipe.Session, character);
            RestoreBefore(log, 2162, 16861);
            await QuestEngine.OnMapEnteredAsync(pipe.Session, map, 0);
            Assert.False(log.ObjectiveDone(16861));

            Assert.True(await QuestFollowers.GiveAsync(pipe.ToClient, 23606, 1));
            pipe.Session.State.MapId = formerWrongMap;
            await QuestEngine.OnMapEnteredAsync(pipe.Session, formerWrongMap, 0);
            Assert.False(log.ObjectiveDone(16861));
            RestoreBefore(log, 2162, 16861, omit: 16860);
            pipe.Session.State.MapId = map;
            await QuestEngine.OnMapEnteredAsync(pipe.Session, map, 0);
            Assert.False(log.ObjectiveDone(16861));

            RestoreBefore(log, 2162, 16861);
            await QuestEngine.OnMapEnteredAsync(pipe.Session, map, 0);
            Assert.True(log.ObjectiveDone(16861));
            Assert.False(log.ObjectiveDone(16862));
            Assert.Equal(1, Equipment.HowMany(23606));
            string after = QuestLog.Pack(log.Run(2162)!);
            await QuestEngine.OnMapEnteredAsync(pipe.Session, map, 0);
            Assert.Equal(after, QuestLog.Pack(log.Run(2162)!));
        }
        finally { Clean(character); }
    }

    [Theory]
    [InlineData(956, true)]
    [InlineData(957, true)]
    [InlineData(955, false)]
    public async Task Celestial_arrival_credits_either_authored_realm_but_not_a_neighbour(int subarea, bool expected)
    {
        long character = 8_906_347_200 + subarea;
        Initialize(character);
        try
        {
            var destination = MapManager.Maps.Values.First(map => map.SubAreaId == subarea);
            await using var pipe = await ClientPipe.OpenAsync(character, character, destination.MapId);
            using var scope = SessionContext.Push(pipe.Session);
            var log = Load(pipe.Session, character);
            RestoreBefore(log, 2191, 17182);
            await QuestEngine.OnMapEnteredAsync(pipe.Session, destination.MapId, subarea);
            Assert.Equal(expected, log.ObjectiveDone(17182));
            Assert.False(log.ObjectiveDone(17183));
            string after = QuestLog.Pack(log.Run(2191)!);
            await QuestEngine.OnMapEnteredAsync(pipe.Session, destination.MapId, subarea);
            Assert.Equal(after, QuestLog.Pack(log.Run(2191)!));
        }
        finally { Clean(character); }
    }

    private static void Initialize(long character)
    {
        Assert.True(File.Exists(Paths.WorldDb));
        DatabaseManager.EnsureProgressionTables();
        Clean(character);
        QuestEngine.Load();
        QuestEngine.ReloadContent();
        Npcs.Initialize();
        if (MapManager.Maps.Count == 0) MapManager.Initialize();
        DungeonManager.Initialize();
    }

    private static QuestLog Load(GameSession session, long character)
    {
        session.State.CharacterLevel = 200;
        QuestEngine.LoadFrom(character);
        return QuestEngine.Log!;
    }

    private static void RestoreBefore(QuestLog log, int quest, int objective, int omit = 0)
    {
        var step = QuestEngine.Book!.Of(quest)!.Steps.Single(s => s.Objectives.Any(o => o.Id == objective));
        var preceding = step.Objectives.TakeWhile(o => o.Id != objective).Select(o => o.Id).Where(id => id != omit);
        log.Restore(quest, step.Id, string.Join(",", preceding), false);
    }

    private static async Task Choose(GameSession session, int npc, long map, long line, int reply)
    {
        Assert.NotNull(NpcDialogues.For(npc, map)!.Line(line)!.Choice(reply));
        session.State.OpenDialogueNpcId = npc;
        session.State.OpenDialogueMapId = map;
        session.State.OpenDialogueMessage = line;
        session.State.LastNpcQuestion = line;
        session.State.LastNpcReplies = new long[] { reply };
        await NpcHandler.ReplyAsync(session, new Game.NpcDialogReplyRequest(reply));
    }

    private static FightInstance Fight(long character, long map, params int[] monsters)
    {
        var fight = new FightInstance(character, map, 0);
        fight.AddPlayer(new Fighter { Id = character, Level = 200, MaxHP = 1000, CurrentHP = 1000 });
        for (int index = 0; index < monsters.Length; index++)
            fight.AddMonster(new Fighter
            {
                Id = -index - 1, MonsterId = monsters[index], IsMonster = true, GradeIndex = 0,
                Level = 50, MaxHP = 100, CurrentHP = 0
            });
        return fight;
    }

    private static void Clean(long character)
    {
        using var db = new SqliteConnection(DatabaseManager.WorldConnectionString);
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = "DELETE FROM CharacterQuests WHERE CharacterId=$c; "
            + "DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterElements WHERE CharacterId=$c;";
        command.Parameters.AddWithValue("$c", character);
        command.ExecuteNonQuery();
    }
}
