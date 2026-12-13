using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Jondo.Unity.Launcher.UI;
using Jondo.Unity.Launcher.UI.Widgets;
using Xunit;
using LauncherProgram = Jondo.Unity.Launcher.Program;

namespace Jondo.Unity.Tests.Launcher;

[Collection("Desktop profile environment")]
public sealed class LauncherStatusPollingTests : IDisposable
{
    private readonly LauncherProgram.LaunchMode _previousMode = LauncherProgram.Mode;

    public LauncherStatusPollingTests() => SetMode(LauncherProgram.LaunchMode.Portable);

    public void Dispose() => SetMode(_previousMode);

    private static void SetMode(LauncherProgram.LaunchMode mode)
        // The headless host does not run Program.Main, so its default is the installer.
        => typeof(LauncherProgram).GetProperty(nameof(LauncherProgram.Mode),
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.SetValue(null, mode);

    [AvaloniaFact]
    public async Task A_slow_probe_leaves_the_dispatcher_free_and_does_not_overlap()
    {
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        bool ranOnUiThread = true;
        var window = new MainWindow(() =>
        {
            Interlocked.Increment(ref calls);
            ranOnUiThread = Dispatcher.UIThread.CheckAccess();
            entered.TrySetResult();
            if (!release.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException();
            return true;
        });
        Task first = window.MirarElEstadoAsync();
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(first.IsCompleted);
            Assert.False(ranOnUiThread);

            var uiWork = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Dispatcher.UIThread.Post(() => uiWork.TrySetResult());
            await uiWork.Task.WaitAsync(TimeSpan.FromSeconds(5));

            Task overlapping = window.MirarElEstadoAsync();
            Assert.True(overlapping.IsCompleted);
            Assert.Equal(1, calls);
            release.Set();
            await first.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(window.FindControl<StatusDot>("PuntoEstado")!.Online);
        }
        finally
        {
            release.Set();
            await first;
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Closing_discards_an_in_flight_result_and_prevents_further_probes()
    {
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        var window = new MainWindow(() =>
        {
            Interlocked.Increment(ref calls);
            entered.TrySetResult();
            if (!release.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException();
            return true;
        });
        Task pending = window.MirarElEstadoAsync();
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            window.Close();
            release.Set();
            await pending.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(window.FindControl<StatusDot>("PuntoEstado")!.Online);
            await window.MirarElEstadoAsync();
            Assert.Equal(1, calls);
        }
        finally
        {
            release.Set();
            await pending;
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task A_failed_probe_releases_the_guard_so_the_next_tick_can_recover()
    {
        int calls = 0;
        var window = new MainWindow(() =>
        {
            if (Interlocked.Increment(ref calls) == 1) throw new IOException("Unavailable server");
            return true;
        });
        try
        {
            await window.MirarElEstadoAsync();
            Assert.False(window.FindControl<StatusDot>("PuntoEstado")!.Online);
            await window.MirarElEstadoAsync();
            Assert.True(window.FindControl<StatusDot>("PuntoEstado")!.Online);
            Assert.Equal(2, calls);
        }
        finally
        {
            window.Close();
        }
    }
}
