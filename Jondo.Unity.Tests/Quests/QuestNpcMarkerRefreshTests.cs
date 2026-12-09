using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Jondo.Unity.World.Quests;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.Quests;

[Collection(AlmanaxTests.AlmanaxClock)]
public sealed class QuestNpcMarkerRefreshTests
{
    const long Character = 8_900_199_801, Peer = 8_900_199_802, Map = 189531146;
    const int Quest = 1998, Step = 2630, Npc = 4342;

    [Fact]
    public async Task Starting_and_reaching_a_same_map_npc_updates_the_marker_snapshot_for_the_owner_only()
    {
        Load();
        try
        {
            var codec = new RecordingCodec(); var peerCodec = new RecordingCodec();
            await using var p = await ClientPipe.OpenAsync(Character, Character, Map, codec: codec);
            await using var peer = await ClientPipe.OpenAsync(Peer, Peer, Map, codec: peerCodec);
            Init(p.Session); Init(peer.Session);
            using var ambient = SessionContext.Push(peer.Session);
            var npc = Assert.Single(Npcs.Of(Map), n => n.NpcId == Npc);
            using (SessionContext.Push(p.Session))
            {
                Assert.True(Npcs.VisibleNow(npc));
                Assert.Contains(Quest, QuestEngine.OfferedRightNowBy(Npc, Map));
            }
            using (await p.Session.EnterTurnAsync())
            {
                Assert.True(await QuestEngine.StartAsync(p.Session, Quest));
                Assert.DoesNotContain(LastMarks(codec, Map), row => row.NpcId == npc.ContextualId
                    && row.QuestsToStart.Contains(Quest));
                AssertNoActorChange(codec, npc.ContextualId);
                Assert.Empty(peerCodec.Frames);
                Assert.Same(peer.Session, SessionContext.Actual);
                codec.Frames.Clear();

                await QuestEngine.TickAsync(p.Session, Quest, 13857);
                await QuestEngine.TickAsync(p.Session, Quest, 13858);
                codec.Frames.Clear();
                await QuestEngine.TickAsync(p.Session, Quest, 13859);
                var reached = Assert.Single(LastMarks(codec, Map), row => row.NpcId == npc.ContextualId);
                Assert.Contains(Quest, reached.QuestsToValidate);
                AssertNoActorChange(codec, npc.ContextualId);
                Assert.Empty(peerCodec.Frames);
                Assert.Same(peer.Session, SessionContext.Actual);
            }
        }
        finally { Clean(); }
    }

    [Fact]
    public async Task Completing_the_quest_removes_it_from_the_marker_snapshot_without_removing_the_npc()
    {
        Load();
        try
        {
            var codec = new RecordingCodec();
            await using var p = await ClientPipe.OpenAsync(Character, Character, Map, codec: codec);
            var log = Init(p.Session);
            var step = QuestEngine.Book!.Step(Step)!;
            log.Restore(Quest, Step, string.Join(",", step.Objectives.Where(o => o.Id != 13879).Select(o => o.Id)), false);
            using var context = SessionContext.Push(p.Session);
            var npc = Assert.Single(Npcs.Of(Map), n => n.NpcId == Npc);
            using (await p.Session.EnterTurnAsync())
            {
                await QuestEngine.SendMarksAsync(p.Session, Map);
                Assert.Contains(LastMarks(codec, Map), row => row.NpcId == npc.ContextualId
                    && row.QuestsToValidate.Contains(Quest));
                codec.Frames.Clear();

                await QuestEngine.TickAsync(p.Session, Quest, 13879);
                Assert.True(log.Finished(Quest));
                Assert.DoesNotContain(LastMarks(codec, Map), row => row.NpcId == npc.ContextualId
                    && (row.QuestsToValidate.Contains(Quest) || row.QuestsToStart.Contains(Quest)));
                AssertNoActorChange(codec, npc.ContextualId);
                Assert.True(Npcs.VisibleNow(npc));
            }
        }
        finally { Clean(); }
    }

    [Theory]
    [InlineData(188746755, 4466)]
    [InlineData(188743685, 4466)]
    [InlineData(188744705, 4488)]
    [InlineData(188746759, 4489)]
    public async Task An_investigators_free_text_reply_marks_the_current_objective_and_clears_after_it_is_done(long map, int npcId)
    {
        Load();
        try
        {
            var codec = new RecordingCodec(); var peerCodec = new RecordingCodec();
            await using var p = await ClientPipe.OpenAsync(Character, Character, map, codec: codec);
            await using var peer = await ClientPipe.OpenAsync(Peer, Peer, map, codec: peerCodec);
            var log = Init(p.Session); Init(peer.Session);
            const int quest = 1977, objective = 14115, stepId = 2648;
            var step = QuestEngine.Book!.Step(stepId)!;
            Assert.Equal(0, Assert.Single(step.Objectives, o => o.Id == objective).NpcId);
            Assert.Null(QuestEngine.Bindings.Of(objective));
            log.Restore(quest, stepId, "14111,14112,14113,14114", false);
            var npc = Assert.Single(Npcs.Of(map), n => n.NpcId == npcId);
            using var ambient = SessionContext.Push(peer.Session);
            using (await p.Session.EnterTurnAsync())
            {
                await QuestEngine.SendMarksAsync(p.Session, map);
                var marked = Assert.Single(LastMarks(codec, map), row => row.NpcId == npc.ContextualId);
                Assert.Contains(quest, marked.QuestsToValidate);
                Assert.Empty(peerCodec.Frames);
                Assert.Same(peer.Session, SessionContext.Actual);
                codec.Frames.Clear();

                Assert.True(await QuestEngine.CompleteByReplyAsync(p.Session, quest, objective));
                Assert.True(log.ObjectiveDone(objective));
                Assert.DoesNotContain(LastMarks(codec, map), row => row.NpcId == npc.ContextualId
                    && row.QuestsToValidate.Contains(quest));
                AssertNoActorChange(codec, npc.ContextualId);
                using (SessionContext.Push(p.Session)) Assert.True(Npcs.VisibleNow(npc));
                Assert.Empty(peerCodec.Frames);
                Assert.Same(peer.Session, SessionContext.Actual);
            }
        }
        finally { Clean(); }
    }

    private static void Load()
    {
        DatabaseManager.EnsureProgressionTables();
        QuestEngine.Load(); QuestEngine.ReloadContent(); Npcs.Initialize();
        Clean();
    }

    private static QuestLog Init(GameSession session)
    {
        session.State.CharacterLevel = 200;
        return session.State.Quests = new QuestLog(QuestEngine.Book!, () => session.State.CharacterLevel, () => session.MapId);
    }

    // The installed native iom handler clears old decorators, then applies this replacement
    // snapshot to actors on the current map. Its lookup uses the contextual ID, not the template.
    private static IReadOnlyList<NpcWithQuest> LastMarks(RecordingCodec codec, long map)
    {
        var snapshots = codec.Frames.Select(f => f.Content).OfType<NpcsMapQuestStatusUpdateEvent>().ToArray();
        Assert.NotEmpty(snapshots);
        var maps = snapshots[^1].MapInformation;
        Assert.All(maps, row => Assert.Equal(map, row.MapId));
        return maps.SelectMany(row => row.NpcsWithQuests).ToArray();
    }

    private static void AssertNoActorChange(RecordingCodec codec, long actor)
    {
        Assert.DoesNotContain(codec.Frames, f => f.Content is ContextRemoveElementEvent e && e.ElementId == actor);
        Assert.DoesNotContain(codec.Frames.Select(f => f.Content).OfType<GameRolePlayShowActorsEvent>()
            .SelectMany(e => e.Actors), row => row.ActorId == actor);
    }

    private static void Clean()
    {
        using var db = new SqliteConnection(DatabaseManager.WorldConnectionString); db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "DELETE FROM CharacterQuests WHERE CharacterId IN ($c,$p); DELETE FROM CharacterAchievementCounters WHERE CharacterId IN ($c,$p); DELETE FROM CharacterItems WHERE CharacterId IN ($c,$p); DELETE FROM CharacterElements WHERE CharacterId IN ($c,$p);";
        cmd.Parameters.AddWithValue("$c", Character); cmd.Parameters.AddWithValue("$p", Peer); cmd.ExecuteNonQuery();
        foreach (var character in new[] { Character, Peer })
            foreach (var quest in new[] { Quest, 1977 }) FollowedQuests.Unfollow(character, quest);
    }

    private sealed class RecordingCodec : IGameCodec
    {
        internal List<GameFrame> Frames = [];
        public byte[] Encode(GameFrame f) { Frames.Add(f); return [0x71, 1]; }
        public GameFrame Decode(ReadOnlySpan<byte> payload) => throw new InvalidOperationException();
    }
}
