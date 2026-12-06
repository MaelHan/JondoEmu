using Jondo.Unity.Server;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.World.Quests;
using Xunit;

namespace Jondo.Unity.Tests.Quests;

[Collection("MapManager")]
public sealed class TebesRegionalQuestMapTests
{
    [Theory]
    [InlineData(5251, 185862149L, 119)]
    [InlineData(5252, 185862149L, 119)]
    [InlineData(5253, 185862149L, 119)]
    [InlineData(7858, 185862149L, 119)]
    [InlineData(8004, 185862149L, 119)]
    [InlineData(12542, 172755456L, 3878)]
    [InlineData(16508, 207884290L, 5632)]
    [InlineData(16509, 207884290L, 0)]
    [InlineData(16507, 207884290L, 0)]
    public void Obsolete_objective_maps_resolve_to_the_current_quest_locations(int objectiveId, long mapId, int npcId)
    {
        var catalogue = new QuestCatalogue();
        Assert.True(catalogue.Ready);
        MapManager.Initialize();
        Npcs.Initialize();
        var objective = catalogue.Objective(objectiveId);
        Assert.NotNull(objective);
        Assert.Equal(mapId, objective!.MapId);
        Assert.NotNull(MapManager.GetMapInfo(mapId));
        if (npcId > 0)
        {
            Assert.Equal(npcId, objective.NpcId);
            Assert.Contains(Npcs.Of(mapId), n => n.NpcId == npcId);
        }
        if (objectiveId == 16507)
        {
            Assert.True(objective.DungeonOnly);
            Assert.Equal(6212, objective.MonsterId);
            Assert.Equal(0L, objective.OnMap);
        }
    }
}
