using Jondo.Unity.Server;
using System.Linq;
using Jondo.Unity.Server.Managers;
using Xunit;

namespace Jondo.Unity.Tests.World;

[Collection("MapManager")]
public sealed class PercyKlopTombTests
{
    [Fact]
    public void The_tomb_entrance_has_the_native_door_action_and_valid_destination()
    {
        MapManager.Initialize();
        if (MapManager.GetMapInfo(153881090) == null) return;
        Interactives.Initialize();
        TeleportManager.Initialize();
        InteractiveRegistry.Initialize();
        Assert.True(TeleportManager.TryGet(153881090, 508995, out var entrance));
        Assert.Equal((361, -1, 184, 153356288L, 396), (entrance.SourceCellId, entrance.InteractiveType, entrance.SkillId, entrance.DestinationMapId, entrance.DestinationCellId));
        Assert.Contains(396, MapManager.WalkableCells[153356288]);
        var door = Assert.Single(InteractiveRegistry.OnMap(153881090), x => x.Element.Id == 508995);
        Assert.Contains(door.Actions, x => x.Kind == InteractiveActionKind.Teleport && x.SkillId == 184);
        Assert.True(TeleportManager.TryGet(153356288, 505686, out var exit));
        Assert.Equal(153881090L, exit.DestinationMapId);
    }
}
