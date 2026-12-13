using System.Linq;
using Jondo.Unity.Launcher;
using Jondo.Unity.World.Content;
using Xunit;

namespace Jondo.Unity.Tests.Content;

public sealed class KlausRetryDialogueTests
{
    [Fact]
    public void Klaus_can_be_challenged_again_after_a_loss_without_another_holy_water()
    {
        var store = NpcDialogueContent.Load(Paths.ContentFile(NpcDialogueContent.AuthoredFile));
        var line = NpcDialogueContent.For(store, 4386, 190840837)!.Line(30614)!;
        bool Active(int q) => q == 2008;
        bool Shown(DialogueChoice c, params int[] done)
            => DialogueLine.Shows(c, Active, _ => false, (_, _) => true, (_, o) => done.Contains(o));
        Assert.DoesNotContain(line.Choices, c => c.Reply == 36951 && Shown(c));
        var first = Assert.Single(line.Choices, c => c.Reply == 36951 && Shown(c, 14190));
        Assert.Equal(14195, first.Completes);
        var retry = Assert.Single(line.Choices, c => c.Reply == 36951 && Shown(c, 14190, 14195));
        Assert.Equal(0, retry.Completes);
        Assert.DoesNotContain(line.Choices, c => c.Reply == 36951 && Shown(c, 14190, 14195, 14191));
    }
}
