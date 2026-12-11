using Jondo.Unity.Launcher;
using Jondo.Unity.World.Content;
using Xunit;

namespace Jondo.Unity.Tests.World;

public sealed class FrigostCarrierTests
{
    [Theory]
    [InlineData(54167842, 8136, 54168407, "Qf=619&Qf=620&Qf=621")]
    [InlineData(54168407, 8133, 54167842, "Qf=619&Qf=620")]
    public void The_carrier_offers_the_destination_from_the_matching_stop(
        long stop, long reply, long destination, string criterion)
    {
        var store = NpcDialogueContent.Load(Paths.ContentFile(NpcDialogueContent.AuthoredFile), _ => { });
        var tree = NpcDialogueContent.For(store, 1286, stop)!;
        var opening = Assert.Single(tree.Openings);
        Assert.Equal("Qf=619&Qf=620", opening.Criterion);
        Assert.Equal(7706, tree.Opening);
        Assert.Equal(7846, Assert.Single(tree.Line(7706)!.Choices).Reply);

        var travel = tree.Line(8145)!.Choice(reply)!;
        Assert.Equal(destination, travel.TeleportsTo);
        Assert.Equal(criterion, travel.Criterion);
        Assert.Equal(0, travel.StartsQuest);
    }
}
