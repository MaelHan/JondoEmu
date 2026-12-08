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
using Jondo.Unity.World.Fights;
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

        [Fact]
        public void Milivar_replaces_points_with_medal_at_four()
        {
            var box = LootBoxes.BoxOf(32384);
            Assert.NotNull(box);
            var low = LootBoxes.Open(box.Value.Group, box.Value.Draws, new Random(2), _ => 3);
            var high = LootBoxes.Open(box.Value.Group, box.Value.Draws, new Random(2), id => id == 29637 ? 4 : 0);
            Assert.Contains((29637, 2), low);
            Assert.DoesNotContain(high, i => i.ItemId == 29637);
            Assert.Contains((32390, 1), high);
            Assert.Contains((32387, 1), high);
        }

        [Fact]
        public async Task Shokipik_from_wheat_to_chocolate_handover()
        {
            const int quest = 2070, stepId = 2723, harvest = 14919, use = 14920, beat = 14921, handover = 14922;
            const int wheat = 20828, chocolate = 20948;
            const long field = 88082705, river = 196871178, giver = 196870156;
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            Npcs.Initialize();
            Clean();
            await using var pipe = await ClientPipe.OpenAsync(Character, Character, field);
            try
            {
                using var context = SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel = 60;
                QuestEngine.LoadFrom(Character);
                var log = QuestEngine.Log!;
                // Start after acceptance, independently of the seasonal opening date.
                var run = log.Restore(quest, stepId, null, false);
                await HarvestDrops.OnGatheredAsync(pipe.Session, 289, river);
                Assert.Equal(0, Equipment.HowMany(wheat));
                Assert.False(log.ObjectiveDone(harvest));
                await HarvestDrops.OnGatheredAsync(pipe.Session, 289, field);
                Assert.Equal(1, Equipment.HowMany(wheat));
                Assert.True(log.ObjectiveDone(harvest));
                await HarvestDrops.OnGatheredAsync(pipe.Session, 289, field);
                Assert.Equal(1, Equipment.HowMany(wheat));
                var uid = Equipment.All.Single(i => i.Template == wheat).Uid;
                await Use(pipe, uid); // Wrong map: cannot summon.
                Assert.False(log.ObjectiveDone(use));
                Assert.Equal(1, Equipment.HowMany(wheat));
                pipe.Session.State.MapId = river;
                await Use(pipe, uid);
                Assert.True(log.ObjectiveDone(use));
                Assert.Equal(0, Equipment.HowMany(wheat));
                Assert.Contains(Npcs.OnMap(river), n => n.NpcId == 4881);
                var encounter = Assert.IsType<NpcFights.Fight>(NpcFights.For(4881, river, 43361));
                var fight = new FightInstance(Character, river, encounter.ArenaMapId);
                fight.AddPlayer(new Fighter { Id = Character, Level = 60, MaxHP = 100, CurrentHP = 100 });
                fight.AddMonster(new Fighter { Id = -1, MonsterId = 5729, GradeIndex = 0, IsMonster = true, MaxHP = 30, CurrentHP = 0, Level = 60 });
                Assert.True(await FightHandler.CheckFightOverAsync(pipe.ToClient, fight));
                Assert.True(log.ObjectiveDone(beat));
                Assert.Equal(1, Equipment.HowMany(chocolate));
                pipe.Session.State.MapId = giver;
                pipe.Session.State.OpenDialogueNpcId = 4880;
                pipe.Session.State.OpenDialogueMapId = giver;
                pipe.Session.State.OpenDialogueMessage = 34447;
                await NpcHandler.ReplyAsync(pipe.Session, new(43385));
                Assert.True(log.ObjectiveDone(handover));
                Assert.True(log.Run(quest)!.Finished);
                Assert.Equal(0, Equipment.HowMany(chocolate));
            }
            finally { Clean(); }
        }

        [Fact]
        public async Task Nidas_hair_drop_unlocks_handover_without_duplicate_item()
        {
            const int quest = 1495, stepId = 2115, item = 15292;
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            Clean();
            await using var pipe = await ClientPipe.OpenAsync(Character, Character, 129500160);
            try
            {
                using var context = SessionContext.Push(pipe.Session);
                QuestEngine.LoadFrom(Character);
                var log = QuestEngine.Log!;
                log.Restore(quest, stepId, null, false);
                Add(item);
                await QuestEngine.OnGatheredAsync(pipe.Session, item, 129500160);
                Assert.True(log.ObjectiveDone(8410));
                Assert.Equal(1, Equipment.HowMany(item));
            }
            finally { Clean(); }
        }

        private static long Add(int template)
        {
            long uid = DatabaseManager.NextItemUid();
            Assert.True(DatabaseManager.InsertCharacterItem(uid, Character, template, 1, Equipment.Bag, ""));
            Equipment.Add(uid, template, 1, Equipment.Bag, "");
            return uid;
        }

        private static Task Use(ClientPipe pipe, long uid) =>
            ItemUseHandler.UseAsync(pipe.Session, new Jondo.Unity.Protocol.Game.ObjectUseRequest(checked((int)uid)));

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
