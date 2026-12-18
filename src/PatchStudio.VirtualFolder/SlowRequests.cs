// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;

namespace PatchStudio.VirtualFolder;

/// <summary>Times the requests a mounted folder answers, and tells of each that took long once it ends, and of each still running long while it runs.</summary>
public sealed class SlowRequests : IDisposable
{
    /// <summary>The least time a request is told of.</summary>
    public static readonly TimeSpan Noticed = TimeSpan.FromMilliseconds(100);

    /// <summary>The time from which a request is told of as slow rather than noticed.</summary>
    public static readonly TimeSpan Slow = TimeSpan.FromSeconds(1);

    /// <summary>The time from which a request is told of while it still runs.</summary>
    public static readonly TimeSpan Stuck = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan Every = TimeSpan.FromSeconds(2);

    private readonly ConcurrentDictionary<Running, byte> _running = new();
    private readonly Action<string> _tell;
    private readonly TimeProvider _clock;
    private readonly ITimer _watch;

    /// <param name="tell">Takes each line told.</param>
    /// <param name="clock">The clock it times by.</param>
    public SlowRequests(Action<string> tell, TimeProvider? clock = null)
    {
        (_tell, _clock) = (tell, clock ?? TimeProvider.System);
        _watch = _clock.CreateTimer(_ => Check(), null, Every, Every);
    }

    /// <summary>Starts timing a request, until the result is disposed.</summary>
    /// <param name="what">The request.</param>
    /// <param name="subject">What it is for: an <see cref="Entry"/>, a path, or null.</param>
    public IDisposable Begin(string what, object? subject)
    {
        var running = new Running(this, what, subject, _clock.GetTimestamp());
        _running[running] = 0;
        return running;
    }

    public void Dispose() => _watch.Dispose();

    // tells of each request running past Stuck, once
    internal void Check()
    {
        foreach (var running in _running.Keys)
        {
            if (!running.Told && _clock.GetElapsedTime(running.Started) is var so && so >= Stuck)
            {
                running.Told = true;
                _tell(Line(
                    string.Create(CultureInfo.InvariantCulture, $"stuck >{Stuck.TotalSeconds:0} s"), running, string.Create(CultureInfo.InvariantCulture, $"still running after {so.TotalSeconds:f1} s, {_running.Count} running")));
            }
        }
    }

    private void End(Running running)
    {
        if (_running.TryRemove(running, out _) && _clock.GetElapsedTime(running.Started) is var took && took >= Noticed)
        {
            var tier = took >= Slow ? string.Create(CultureInfo.InvariantCulture, $"slow >{Slow.TotalSeconds:0} s") : string.Create(CultureInfo.InvariantCulture, $"slow >{Noticed.TotalMilliseconds:0} ms");
            _tell(Line(tier, running, string.Create(CultureInfo.InvariantCulture, $"took {took.TotalSeconds:f3} s")));
        }
    }

    private static string Line(string tier, Running running, string how) => $"{tier}: {running.What} {Named(running.Subject)} {how}";

    private static string Named(object? subject) => subject switch
    {
        Entry entry => PathOf(entry),
        null => "-",
        _ => subject.ToString() ?? "-",
    };

    private static string PathOf(Entry entry) => entry.Parent is { } above ? $"{PathOf(above)}/{entry.Name}" : "";

    private sealed class Running(SlowRequests owner, string what, object? subject, long started) : IDisposable
    {
        public string What => what;

        public object? Subject => subject;

        public long Started => started;

        public bool Told { get; set; }

        public void Dispose() => owner.End(this);
    }
}
