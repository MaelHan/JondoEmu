using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;

namespace Jondo.Unity.Launcher;

internal enum ClientStartupPhase { None, Starting, Delayed, CheckWindow }

/// <summary>Track the exact Windows launch until Unity presents a responsive, initialized window.</summary>
/// <remarks>A process existing is not proof of readiness. On 3.6.10.11 the support module
/// sometimes initializes over 110 seconds after the mods have loaded. Never treat that delay
/// as a crash, terminate a client automatically, or let a stale launch remove a newer one.</remarks>
internal sealed class ClientStartupTracker
{
    private sealed record Launch(string Identity, long StartedAt);
    private readonly ConcurrentDictionary<long, Launch> _pending = new();

    internal void Begin(long account, string identity) => _pending[account] = new(identity, Stopwatch.GetTimestamp());

    internal bool Tracks(long account, string identity)
        => _pending.TryGetValue(account, out var launch) && launch.Identity == identity;

    internal void End(long account, string identity)
    {
        if (_pending.TryGetValue(account, out var launch) && launch.Identity == identity)
            _pending.TryRemove(new KeyValuePair<long, Launch>(account, launch));
    }

    internal ClientStartupPhase PhaseFor(long account)
        => _pending.TryGetValue(account, out var launch)
            ? Classify(Stopwatch.GetElapsedTime(launch.StartedAt)) : ClientStartupPhase.None;

    internal static ClientStartupPhase Classify(TimeSpan elapsed)
        => elapsed.TotalSeconds >= 180 ? ClientStartupPhase.CheckWindow
            : elapsed.TotalSeconds >= 20 ? ClientStartupPhase.Delayed : ClientStartupPhase.Starting;

    internal static bool HasGameTitle(string? title)
        => !string.IsNullOrWhiteSpace(title)
            && !string.Equals(title.Trim(), "Dofus", StringComparison.OrdinalIgnoreCase)
            && title.Contains("Dofus", StringComparison.OrdinalIgnoreCase);

    internal static bool WindowReady(IntPtr window, string? title, bool responding)
        => window != IntPtr.Zero && responding && HasGameTitle(title);
}
