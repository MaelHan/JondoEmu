using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.Text.Json;
using Jondo.Unity.Launcher;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Jondo.Unity.World.Fights;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.Quests;

[Collection("WantedPosters")]
public sealed class WantedNoticeHandInTests
{
    [Fact]
    public async Task Wanted_catalogue_captures_and_hands_in_each_regular_bounty_once()
    {
        DatabaseManager.EnsureProgressionTables();
        MapManager.Initialize();
        Npcs.Initialize();
        QuestEngine.Load();
        QuestEngine.ReloadContent();
        using var data = JsonDocument.Parse(File.ReadAllText(Paths.WantedJson));
        WantedPosters.LoadFrom(data.RootElement);

        Assert.Equal(81, WantedPosters.All.Count);
        Assert.Equal(2358, Assert.Single(WantedPosters.ByQuest(1714)!.Jailers).Npc);
        Assert.DoesNotContain(WantedPosters.All.SelectMany(wanted => wanted.Jailers)
            .Where(report => report.Deliver != 0)
            .GroupBy(report => (report.Npc, report.Deliver)), replies => replies.Count() > 1);
        foreach (var wanted in WantedPosters.All.OrderBy(wanted => wanted.Quest))
        {
            var step = Assert.Single(QuestEngine.Book!.Of(wanted.Quest)!.Steps);
            Assert.Equal(new[] { wanted.Catch, wanted.Deliver }, step.Objectives.Select(objective => objective.Id));
            var jailer = wanted.Jailers.First(j => j.Deliver != 0);
            var map = wanted.Map != 0
                ? wanted.Map
                : Npcs.AllSpawns.First(spawn => spawn.NpcId == jailer.Npc).MapId;

            long character = 8_906_500_000 + wanted.Quest;
            Clear(character);
            try
            {
                await using var pipe = await ClientPipe.OpenAsync(character, character, map);
                using var scope = SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel = 200;
                QuestEngine.LoadFrom(character);
                var log = QuestEngine.Log!;
                // Start with an accepted notice so the test isolates the capture and hand-in handlers.
                log.Restore(wanted.Quest, step.Id, null, false);
                Assert.DoesNotContain((long)jailer.Deliver, WantedHandler.OpeningReplies(jailer.Npc, map));

                var fight = new FightInstance(character, map, 0);
                fight.AddPlayer(new Fighter { Id = character, Level = 200, MaxHP = 1000, CurrentHP = 1000 });
                fight.AddMonster(new Fighter { Id = -1, MonsterId = wanted.Monster, IsMonster = true, Level = 1, MaxHP = 100, CurrentHP = 0 });

                await WantedHandler.FightEndedAsync(pipe.ToClient, fight, won: false);
                Assert.False(log.ObjectiveDone(wanted.Catch));
                await WantedHandler.FightEndedAsync(pipe.ToClient, fight, won: true);
                Assert.True(log.ObjectiveDone(wanted.Catch), $"Missing capture: quest {wanted.Quest}");
                Assert.Equal(1, Equipment.HowMany(wanted.Follower));
                Assert.Contains((long)jailer.Deliver, WantedHandler.OpeningReplies(jailer.Npc, map));

                var rewards = step.Rewards.Where(reward => reward.For(200))
                    .SelectMany(reward => reward.Items)
                    .GroupBy(item => item.Item)
                    .ToDictionary(group => group.Key, group => group.Sum(item => item.Count));
                var before = rewards.Keys.ToDictionary(item => item, item => Equipment.HowMany(item));
                var beforeKamas = pipe.Session.State.Kamas;
                await WantedHandler.ReplyAsync(pipe.ToClient, jailer.Npc, map, jailer.Deliver);
                Assert.True(log.Finished(wanted.Quest), $"Missing delivery: quest {wanted.Quest}");
                Assert.Equal(0, Equipment.HowMany(wanted.Follower));
                Assert.DoesNotContain((long)jailer.Deliver, WantedHandler.OpeningReplies(jailer.Npc, map));
                foreach (var reward in rewards)
                    Assert.Equal(before[reward.Key] + reward.Value, Equipment.HowMany(reward.Key));
                long firstKamas = pipe.Session.State.Kamas;
                Assert.True(firstKamas >= beforeKamas);
                await WantedHandler.ReplyAsync(pipe.ToClient, jailer.Npc, map, jailer.Deliver);
                Assert.Equal(firstKamas, pipe.Session.State.Kamas);
                foreach (var reward in rewards)
                    Assert.Equal(before[reward.Key] + reward.Value, Equipment.HowMany(reward.Key));
            }
            finally
            {
                Clear(character);
            }
        }
    }

    private static void Clear(long character)
    {
        using var db = new SqliteConnection(DatabaseManager.WorldConnectionString);
        db.Open();
        using var statement = db.CreateCommand();
        statement.CommandText =
            "DELETE FROM CharacterQuests WHERE CharacterId=$id; " +
            "DELETE FROM CharacterItems WHERE CharacterId=$id; " +
            "DELETE FROM CharacterAchievementCounters WHERE CharacterId=$id;";
        statement.Parameters.AddWithValue("$id", character);
        statement.ExecuteNonQuery();
    }
}
