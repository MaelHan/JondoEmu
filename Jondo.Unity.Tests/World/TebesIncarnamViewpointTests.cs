using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Launcher;
using Jondo.Unity.Protocol;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Microsoft.Data.Sqlite;
using Xunit;
using Wire = Jondo.Unity.Tests.Combat.PortalTests.Wire;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.World
{
    [Collection("MapManager")]
    public sealed class TebesIncarnamViewpointTests
    {
        private const long Character = 8_900_102_519;

        private static void Load()
        {
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            Interactives.Initialize();
            TeleportManager.Initialize();
            Resources.Initialize();
            InteractiveRegistry.Initialize();
        }

        private static void Clean()
        {
            using var db = new SqliteConnection(DatabaseManager.WorldConnectionString);
            db.Open();
            using var command = db.CreateCommand();
            command.CommandText = "DELETE FROM CharacterQuests WHERE CharacterId = $c; DELETE FROM CharacterElements WHERE CharacterId = $c;";
            command.Parameters.AddWithValue("$c", Character);
            command.ExecuteNonQuery();
        }

        [Theory]
        [InlineData(154010374, 489417, 316, 438, 4)]
        [InlineData(154010374, 489417, 314, 443, 4)]
        [InlineData(154010374, 489417, 312, 441, 4)]
        [InlineData(154010374, 489417, 311, 442, 4)]
        [InlineData(154010113, 489418, 315, 444, 3)]
        [InlineData(154010113, 489418, 313, 440, 3)]
        [InlineData(154010113, 489418, 310, 439, 3)]
        public async Task Each_native_action_opens_its_own_document(long map, int element, int skill, int document, int count)
        {
            Load();
            Clean();
            try
            {
                await using var wire = await Wire.Open(Character);
                using var context = SessionContext.Push(wire.Session);
                wire.Session.State.MapId = map;
                QuestEngine.LoadFrom(Character);
                var scope = MapInteractiveMessages.Snapshot(map, 0).Elements.Single(e => e.ElementId == element);
                Assert.Equal(count, scope.EnabledSkills.Count);
                Assert.Equal(count, scope.EnabledSkills.Select(s => s.SkillInstanceUid).Distinct().Count());
                var action = scope.EnabledSkills.Single(s => s.SkillId == skill);

                // The panorama is available even without a quest.
                await InteractiveActionHandler.UseAsync(wire.Session,
                    ConnectionProtocol.Push(Op.Iwo, Pb.New().Var(1, action.SkillInstanceUid).Var(2, element).Build()));
                var frames = await wire.Drain();
                Assert.Contains(frames, f => f.Op == Op.Iwn);
                var payload = Assert.Single(frames, f => f.Op == Op.Kkt).Payload;
                Assert.Equal((long)document, ProtoMessage.Parse(payload).Fields.Single(f => f.FieldNumber == 2).VarIntValue);
                Assert.Null(QuestEngine.Log!.Run(1641));
                Assert.True(await ReadingItemHandler.CloseAsync(wire.Session.Stream!));
                Assert.Contains(await wire.Drain(), f => f.Op == Op.Kld);
            }
            finally { Clean(); }
        }

        [Theory]
        [InlineData(154010374, 489417, 9823, 9824, 316, "")]
        [InlineData(154010113, 489418, 9825, 9826, 315, "9823,9824")]
        public async Task Valid_view_obeys_talk_prerequisite_and_never_credits_an_invalid_skill(
            long map, int element, int talk, int objective, int skill, string prior)
        {
            Load();
            Clean();
            try
            {
                await using var wire = await Wire.Open(Character);
                using var context = SessionContext.Push(wire.Session);
                wire.Session.State.MapId = map;
                QuestEngine.LoadFrom(Character);
                var run = QuestEngine.Log!.Restore(1641, 2261, prior, finished: false);
                var instance = MapInteractiveMessages.Snapshot(map, 0).Elements.Single(e => e.ElementId == element)
                    .EnabledSkills.Single(s => s.SkillId == skill).SkillInstanceUid;

                await Use(instance);
                Assert.DoesNotContain(objective, run.Done);
                Assert.Contains(await wire.Drain(), f => f.Op == Op.Kkt);
                await ReadingItemHandler.CloseAsync(wire.Session.Stream!);
                await wire.Drain();

                run.Done.Add(talk);
                await Use(99999999);
                Assert.DoesNotContain(objective, run.Done);
                Assert.Empty(await wire.Drain());

                await Use(instance);
                Assert.Contains(objective, run.Done);
                Assert.Contains(await wire.Drain(), f => f.Op == Op.Kkt);

                Task Use(int id) => InteractiveActionHandler.UseAsync(wire.Session,
                    ConnectionProtocol.Push(Op.Iwo, Pb.New().Var(1, id).Var(2, element).Build()));
            }
            finally { Clean(); }
        }
    }
}

