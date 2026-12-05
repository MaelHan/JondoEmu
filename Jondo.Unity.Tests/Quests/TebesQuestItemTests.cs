using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Launcher;
using Jondo.Unity.Protocol;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.Quests
{
    [Collection(AlmanaxTests.AlmanaxClock)]
    public sealed class TebesQuestItemTests
    {
        private const long Character = 8_900_102_583;

        [Theory]
        [InlineData(2538, 32379, 32378, 5)]
        [InlineData(2539, 32382, 32387, 1)]
        [InlineData(2540, 32383, 29634, 3)]
        [InlineData(2541, 32385, 29635, 1)]
        [InlineData(2542, 32386, 29636, 2)]
        [InlineData(2543, 32384, 29637, 2)]
        public async Task Quest_chest_grants_loot_and_completes_quest(int quest, int chest, int reward, int count)
        {
            Assert.True(File.Exists(Paths.WorldDb));
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            var step = QuestEngine.Book!.Of(quest)!.Steps.Single();
            Clean();
            await using var pipe = await ClientPipe.OpenAsync(Character, Character, 128452097);
            try
            {
                using (SessionContext.Push(pipe.Session))
                {
                    pipe.Session.State.CharacterLevel = 200;
                    QuestEngine.LoadFrom(Character);
                    QuestEngine.Log!.Restore(quest, step.Id, packed: null, finished: false);
                    long uid = Add(chest);
                    await Use(pipe, uid);
                    Assert.Equal(0, Equipment.HowMany(chest));
                    Assert.Equal(count, Equipment.HowMany(reward));
                    Assert.True(QuestEngine.Log.Run(quest)!.Finished);
                    if (quest != 2538) Assert.Equal(1, Equipment.HowMany(32387));
                    await Use(pipe, uid);
                    Assert.Equal(count, Equipment.HowMany(reward));
                    if (quest != 2538) Assert.Equal(1, Equipment.HowMany(32387));
                }
            }
            finally { Clean(); }
        }

        [Fact]
        public void Daily_hunt_has_one_token_and_one_or_two_transformations()
        {
            var box = LootBoxes.BoxOf(32382);
            Assert.NotNull(box);
            var expected = new[] {32398, 32399, 32400, 32401, 32402, 32404, 32408, 32434};
            var random = new Random(87);
            for (int n = 0; n < 100; n++)
            {
                var loot = LootBoxes.Open(box.Value.Group, box.Value.Draws, random);
                Assert.Equal(1, loot.Where(i => i.ItemId == 32387).Sum(i => i.Quantity));
                var cosmetics = loot.Where(i => i.ItemId != 32387).ToArray();
                Assert.InRange(cosmetics.Sum(i => i.Quantity), 1, 2);
                Assert.All(cosmetics, i => Assert.Contains(i.ItemId, expected));
            }
        }

        [Theory]
        [InlineData(1895, 12922)]
        [InlineData(1896, 12945)]
        public async Task Sutol_requires_and_consumes_sacred_juice(int quest, int objective)
        {
            Assert.True(File.Exists(Paths.WorldDb));
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            var step = QuestEngine.Book!.Of(quest)!.Steps.Single();
            Clean();
            await using var pipe = await ClientPipe.OpenAsync(Character, Character, 128452097);
            try
            {
                using (SessionContext.Push(pipe.Session))
                {
                    pipe.Session.State.CharacterLevel = 200;
                    QuestEngine.LoadFrom(Character);
                    QuestEngine.Log!.Restore(quest, step.Id, packed: null, finished: false);
                    var run = QuestEngine.Log.Run(quest)!;
                    foreach (var before in step.Objectives.TakeWhile(o => o.Id != objective))
                        run.Done.Add(before.Id);
                    long uid = Add(10530);
                    // The flower alone must neither complete the objective nor disappear.
                    await Use(pipe, uid);
                    Assert.DoesNotContain(objective, run.Done);
                    Assert.Equal(1, Equipment.HowMany(10530));
                    Add(19134);
                    await Use(pipe, uid);
                    Assert.Contains(objective, run.Done);
                    Assert.Equal(0, Equipment.HowMany(10530));
                    Assert.Equal(0, Equipment.HowMany(19134));
                    Assert.Equal(1, Equipment.HowMany(19135));
                }
            }
            finally { Clean(); }
        }

        [Theory]
        [InlineData(13640, 4272, 184288258)]
        [InlineData(16601, 5700, 205259266)]
        public void Use_binding_reveals_the_right_quest_npc(int objective, int npc, long map)
        {
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            var binding = QuestEngine.Bindings.Of(objective);
            Assert.NotNull(binding);
            Assert.Equal(npc, binding!.ShowsNpc);
            Assert.Equal(map, binding.MapId);
        }

        private static long Add(int template)
        {
            long uid = DatabaseManager.NextItemUid();
            Assert.True(DatabaseManager.InsertCharacterItem(uid, Character, template, 1, Equipment.Bag, ""));
            Equipment.Add(uid, template, 1, Equipment.Bag, "");
            return uid;
        }

        private static Task Use(ClientPipe pipe, long uid) =>
            ItemUseHandler.UseAsync(pipe.Session, ConnectionProtocol.Push(Op.Iuu, Pb.New().Var(3, uid).Build()));

        private static void Clean()
        {
            using var db = new SqliteConnection(DatabaseManager.WorldConnectionString);
            db.Open();
            using var command = db.CreateCommand();
            command.CommandText = "DELETE FROM CharacterQuests WHERE CharacterId = $character; " +
                                  "DELETE FROM CharacterItems WHERE CharacterId = $character;";
            command.Parameters.AddWithValue("$character", Character);
            command.ExecuteNonQuery();
        }
    }
}
