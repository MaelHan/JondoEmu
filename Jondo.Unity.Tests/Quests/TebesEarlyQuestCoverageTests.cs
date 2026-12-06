using System.Linq;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.World.Quests;
using Xunit;

namespace Jondo.Unity.Tests.Quests;

[Collection("MapManager")]
public sealed class TebesEarlyQuestCoverageTests
{
    [Fact]
    public void Every_catalogue_objective_through_level_twenty_names_an_existing_map()
    {
        var catalogue = new QuestCatalogue();
        Assert.True(catalogue.Ready);
        MapManager.Initialize();
        var quests = catalogue.All().Where(q => q.LevelMin <= 20).ToArray();
        Assert.True(quests.Length >= 570);
        var missing = quests.SelectMany(q => q.Steps.SelectMany(s => s.Objectives)
            .Where(o => o.MapId > 0 && MapManager.GetMapInfo(o.MapId) == null)
            .Select(o => $"{q.Id}/{o.Id}: {o.MapId}")).ToArray();
        Assert.True(missing.Length == 0, string.Join(Environment.NewLine, missing));
    }

    [Fact]
    public void Early_world_quest_givers_and_objective_npcs_exist_on_their_catalogue_maps()
    {
        var catalogue = new QuestCatalogue();
        Assert.True(catalogue.Ready);
        Npcs.Initialize();
        MapManager.Initialize();
        var quests = catalogue.All().Where(q => q.LevelMin <= 20 && q.CategoryId is 2 or 3 or 4 or 19 or 24).ToArray();
        Assert.Equal(24, quests.Count(q => q.CategoryId == 19));
        Assert.True(quests.Length >= 80);
        var issues = new List<string>();
        foreach (var quest in quests)
        {
            foreach (var giver in quest.Givers.Where(g => g.MapId > 0 && g.NpcId > 0))
            {
                // The old alternative Sacrier temple room still exists, but the measured
                // Makdo Peul placement is on 183767050. The 470 criterion names only that room.
                // Require the confirmed giver, rather than inventing a second copy of him.
                if (quest.Id is 463 or 470 && giver.NpcId == 443 && giver.MapId == 183767044
                    && Npcs.Of(183767050).Any(n => n.NpcId == 443)) continue;
                if (!Npcs.Of(giver.MapId).Any(n => n.NpcId == giver.NpcId))
                    issues.Add($"Quest {quest.Id}: giver {giver.NpcId} missing on {giver.MapId}");
            }
            foreach (var objective in quest.Steps.SelectMany(s => s.Objectives).Where(o => o.MapId > 0))
            {
                if (MapManager.GetMapInfo(objective.MapId) == null)
                    issues.Add($"Quest {quest.Id} objective {objective.Id}: map {objective.MapId} missing");
                if (objective.NpcId > 0 && !Npcs.Of(objective.MapId).Any(n => n.NpcId == objective.NpcId))
                    issues.Add($"Quest {quest.Id} objective {objective.Id}: NPC {objective.NpcId} missing on {objective.MapId}");
            }
        }
        Assert.True(issues.Count == 0, string.Join(Environment.NewLine, issues));
        Assert.Equal(192939010L, catalogue.Objective(10303)!.MapId);
        Assert.Contains(Npcs.Of(192939010), n => n.NpcId == 3078);
        Assert.Contains(Npcs.Of(192939010), n => n.NpcId == 600);
        Assert.Contains(Npcs.Of(183767050), n => n.NpcId == 443);
    }
}
