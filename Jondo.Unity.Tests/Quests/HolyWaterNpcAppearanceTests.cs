using Jondo.Unity.Protocol.Game;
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
public sealed class HolyWaterNpcAppearanceTests
{
    const long Character = 8_900_200_801, Peer = 8_900_200_802;
    const int Quest = 2008, Step = 2651;

    [Theory]
    [InlineData(190842368, 4383, 19749, 14181, 19761)]
    [InlineData(190841859, 4384, 19761, 14188, 19762)]
    [InlineData(190840837, 4386, 19762, 14190, 0)]
    public async Task Using_each_holy_water_emits_one_spirit_for_its_owner_only(
        long map, int npcId, int water, int objective, int nextWater)
    {
        DatabaseManager.EnsureProgressionTables();
        QuestEngine.Load(); QuestEngine.ReloadContent(); Npcs.Initialize();
        Clean();
        try
        {
            var codec = new RecordingCodec(); var peerCodec = new RecordingCodec();
            await using var p = await ClientPipe.OpenAsync(Character, Character, map, codec: codec);
            await using var peer = await ClientPipe.OpenAsync(Peer, Peer, map, codec: peerCodec);
            var log = Init(p.Session); Init(peer.Session);
            var step = QuestEngine.Book!.Step(Step)!;
            Assert.Contains(step.Objectives, o => o.Id == objective);
            // Prepare the actual quest immediately before this use, including arrival at the grave.
            // The action under test is the inventory request, not a direct tick or a spawn helper.
            log.Restore(Quest, Step, string.Join(",", step.Objectives.TakeWhile(o => o.Id != objective).Select(o => o.Id)), false);
            var spirit = Assert.Single(Npcs.Of(map), n => n.NpcId == npcId);
            long uid;
            using (SessionContext.Push(p.Session))
            {
                Assert.DoesNotContain(Npcs.OnMap(map), n => n.NpcId == npcId);
                uid = DatabaseManager.NextItemUid();
                Assert.True(DatabaseManager.InsertCharacterItem(uid, Character, water, 1, Equipment.Bag, ""));
                Equipment.Add(uid, water, 1, Equipment.Bag, "");
                Assert.Equal(1, Equipment.HowMany(water));
            }

            using var ambient = SessionContext.Push(peer.Session);
            Assert.DoesNotContain(Npcs.OnMap(map), n => n.NpcId == npcId);
            using (await p.Session.EnterTurnAsync())
            {
                codec.Frames.Clear(); peerCodec.Frames.Clear();
                await ItemUseHandler.UseAsync(p.Session, new ObjectUseRequest(checked((int)uid)));

                Assert.True(log.ObjectiveDone(objective));
                // Count by template as well as actor ID: different placements must not hide a duplicate.
                var shown = Assert.Single(ShownNpcs(codec).Where(a => a.Npc.NpcId == npcId));
                Assert.Equal(spirit.ContextualId, shown.Actor.ActorId);
                Assert.DoesNotContain(codec.Frames, f => f.Content is ContextRemoveElementEvent e && e.ElementId == spirit.ContextualId);
                using (SessionContext.Push(p.Session))
                {
                    Assert.Single(Npcs.OnMap(map), n => n.NpcId == npcId);
                    Assert.Equal(0, Equipment.HowMany(water));
                    if (nextWater != 0) Assert.Equal(1, Equipment.HowMany(nextWater));
                }
                Assert.Same(peer.Session, SessionContext.Actual);
                Assert.Empty(peerCodec.Frames);
                Assert.DoesNotContain(Npcs.OnMap(map), n => n.NpcId == npcId);

                // A repeated client request for the consumed stack cannot announce the spirit again.
                codec.Frames.Clear();
                await ItemUseHandler.UseAsync(p.Session, new ObjectUseRequest(checked((int)uid)));
                Assert.Empty(ShownNpcs(codec).Where(a => a.Npc.NpcId == npcId));
                Assert.DoesNotContain(codec.Frames, f => f.Content is QuestObjectiveValidatedEvent);
                using (SessionContext.Push(p.Session))
                {
                    Assert.Equal(0, Equipment.HowMany(water));
                    if (nextWater != 0) Assert.Equal(1, Equipment.HowMany(nextWater));
                }
                Assert.Empty(peerCodec.Frames);
                Assert.Same(peer.Session, SessionContext.Actual);
            }
        }
        finally { Clean(); }
    }

    private static QuestLog Init(GameSession session)
    {
        session.State.CharacterLevel = 200;
        return session.State.Quests = new QuestLog(QuestEngine.Book!, () => session.State.CharacterLevel, () => session.MapId);
    }

    private static IEnumerable<(ActorPositionInformation Actor, NpcStaticInformation Npc)> ShownNpcs(RecordingCodec codec)
    {
        foreach (var actor in codec.Frames.Select(f => f.Content).OfType<GameRolePlayShowActorsEvent>().SelectMany(e => e.Actors))
            if (actor.ActorInformation?.ActorCase is ActorInformationCaseRolePlayActor { Value.ActorCase: RolePlayActorCaseNpcStaticInformation npc })
                yield return (actor, npc.Value);
    }

    private static void Clean()
    {
        using var db = new SqliteConnection(DatabaseManager.WorldConnectionString); db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "DELETE FROM CharacterQuests WHERE CharacterId IN ($c,$p); DELETE FROM CharacterAchievementCounters WHERE CharacterId IN ($c,$p); DELETE FROM CharacterItems WHERE CharacterId IN ($c,$p); DELETE FROM CharacterElements WHERE CharacterId IN ($c,$p);";
        cmd.Parameters.AddWithValue("$c", Character); cmd.Parameters.AddWithValue("$p", Peer); cmd.ExecuteNonQuery();
        FollowedQuests.Unfollow(Character, Quest); FollowedQuests.Unfollow(Peer, Quest);
    }

    private sealed class RecordingCodec : IGameCodec
    {
        internal List<GameFrame> Frames = [];
        public byte[] Encode(GameFrame f) { Frames.Add(f); return [0x71, 1]; }
        public GameFrame Decode(ReadOnlySpan<byte> payload) => throw new InvalidOperationException();
    }
}
