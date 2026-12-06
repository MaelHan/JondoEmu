using JondoFix;
using Xunit;

namespace Jondo.Unity.Tests.Launcher;

public sealed class QaFocusStateTests
{
    [Theory]
    [InlineData(true, true, 10u, 20u, false)] // stale Unity focus, another app owns input
    [InlineData(true, false, 10u, 10u, true)] // stale Unity blur, our client owns input
    [InlineData(true, true, 10u, 10u, true)]
    [InlineData(true, false, 10u, 20u, false)]
    [InlineData(true, false, 10u, 0u, true)] // no trustworthy foreground owner
    [InlineData(true, false, 0u, 20u, true)]
    [InlineData(false, true, 10u, 20u, true)]
    [InlineData(false, false, 10u, 10u, false)]
    public void FocusOwnershipNeverTrustsStaleUnityOnWindows(bool windows, bool unityFocused, uint own, uint foreground, bool expected)
        => Assert.Equal(expected, QaFocusState.Evaluate(windows, unityFocused, own, foreground));
}
