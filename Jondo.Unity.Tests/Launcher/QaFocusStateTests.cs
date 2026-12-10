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

    [Theory]
    [InlineData(false, true, "DofusQA_Tower_123", "Default", true)]
    [InlineData(false, true, "Default", "Winlogon", true)]
    [InlineData(true, true, "DofusQA_Tower_123", "Default", false)] // current desktop became active
    [InlineData(false, false, "DofusQA_Tower_123", "Default", false)] // input observation is no longer current
    [InlineData(null, true, "DofusQA_Tower_123", "Default", false)] // failed current-desktop query
    [InlineData(false, null, "DofusQA_Tower_123", "Default", false)] // failed input-desktop query
    [InlineData(false, true, "Default", "Default", false)]
    [InlineData(false, true, "DEFAULT", "default", false)] // desktop names are case-insensitive
    [InlineData(false, true, null, "Default", false)]
    [InlineData(false, true, "DofusQA_Tower_123", null, false)]
    [InlineData(false, true, "", "Default", false)]
    [InlineData(false, true, "DofusQA_Tower_123", " ", false)]
    public void InactiveDesktopRequiresConsistentOsStateAndDistinctKnownNames(
        bool? currentReceivesInput, bool? inputReceivesInput, string currentName, string inputName, bool expected)
    {
        bool proven = QaFocusState.IsKnownInactiveDesktop(currentReceivesInput, inputReceivesInput, currentName, inputName);
        Assert.Equal(expected, proven);
        // The actual regression: inactive desktops have no foreground HWND.
        // An incomplete proof must keep that ambiguous situation fail-closed.
        Assert.Equal(!expected, QaFocusState.Evaluate(true, false, 10u, 0u, proven));
    }

    [Theory]
    [InlineData(true, true, 10u, 0u, true, false)]
    [InlineData(true, false, 10u, 0u, true, false)]
    [InlineData(true, true, 10u, 10u, true, false)] // stale foreground cannot override positive inactive-desktop evidence
    [InlineData(true, false, 10u, 0u, false, true)]
    [InlineData(true, false, 10u, 10u, false, true)]
    [InlineData(true, true, 10u, 20u, false, false)]
    [InlineData(false, true, 10u, 0u, true, true)] // Windows desktop facts do not change other platforms
    [InlineData(false, false, 10u, 10u, true, false)]
    public void DesktopEvidenceOnlyOverridesWindowsFocusWhenProven(
        bool windows, bool unityFocused, uint own, uint foreground, bool inactiveProven, bool expected)
        => Assert.Equal(expected, QaFocusState.Evaluate(windows, unityFocused, own, foreground, inactiveProven));
}
