using System;
using Jondo.Unity.Launcher;
using Xunit;

namespace Jondo.Unity.Tests.Launcher;

public sealed class ClientStartupTests
{
    [Theory]
    [InlineData("Dofus", true, false)]
    [InlineData("Dofus", false, false)]
    [InlineData("Dofus 3.6.10.11 - Release", false, false)]
    [InlineData("Dofus 3.6.10.11 - Release", true, true)]
    [InlineData("Dofus 3.8.1.2 - Release", true, true)]
    [InlineData("", true, false)]
    public void White_shell_and_unresponsive_windows_are_not_ready(string title, bool responding, bool expected)
        => Assert.Equal(expected, ClientStartupTracker.WindowReady(new IntPtr(1), title, responding));

    [Fact]
    public void A_missing_window_is_not_ready()
        => Assert.False(ClientStartupTracker.WindowReady(IntPtr.Zero, "Dofus 3.6.10.11 - Release", true));

    [Fact]
    public void The_observed_113_second_delay_is_slow_not_failed()
    {
        Assert.Equal(ClientStartupPhase.Starting, ClientStartupTracker.Classify(TimeSpan.FromSeconds(19)));
        Assert.Equal(ClientStartupPhase.Delayed, ClientStartupTracker.Classify(TimeSpan.FromSeconds(113)));
        Assert.Equal(ClientStartupPhase.CheckWindow, ClientStartupTracker.Classify(TimeSpan.FromSeconds(180)));
    }

    [Fact]
    public void A_stale_exit_cannot_clear_a_replacement_or_other_account()
    {
        var tracker = new ClientStartupTracker();
        tracker.Begin(1, "old"); tracker.Begin(2, "other"); tracker.Begin(1, "new");
        tracker.End(1, "old");
        Assert.True(tracker.Tracks(1, "new"));
        Assert.True(tracker.Tracks(2, "other"));
        tracker.End(1, "new");
        Assert.Equal(ClientStartupPhase.None, tracker.PhaseFor(1));
        Assert.True(tracker.Tracks(2, "other"));
    }
}
