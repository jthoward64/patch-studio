// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using PatchStudio.Core.Logging;
using PatchStudio.Logging;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The work that holds up the window: input is held at once, and the work shown once it has gone on a moment, so quick work does not flash it.</summary>
internal sealed class BusyOverlay : ReactiveObject, IDisposable
{
    /// <summary>How long work goes on before it is shown.</summary>
    public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(200);

    /// <summary>How often the time left counts down between reports.</summary>
    public static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    /// <summary>How many of timed work's latest reports its rate is read from.</summary>
    public const int Reports = 3;

    private static readonly TimeSpan Longest = TimeSpan.FromDays(1);

    private readonly IScheduler _ui;
    private readonly IDisposable _subscription;
    private readonly List<(DateTimeOffset At, double Done)> _reports = [];
    private (DateTimeOffset At, TimeSpan Left)? _estimate;
    private IDisposable? _ticking;
    private BusyWork? _current;
    private (string Text, long Started)? _logged;
    private IDisposable? _pending;

    /// <param name="work">The work going on, null for none.</param>
    /// <param name="scheduler">Where it is shown and timed; the UI thread when null.</param>
    public BusyOverlay(IObservable<BusyWork?> work, IScheduler? scheduler = null)
    {
        var ui = _ui = scheduler ?? RxSchedulers.MainThreadScheduler;
        _subscription = work.ObserveOn(ui).Subscribe(w =>
        {
            _current = w;
            Working = w is not null;
            LogChange(w);
            Estimate(w);
            if (w is null)
            {
                _pending?.Dispose();
                _pending = null;
                Shown = null;
            }
            else if (Shown is not null)
            {
                Shown = w;
            }
            else
            {
                _pending ??= ui.Schedule(Delay, () =>
                {
                    _pending = null;
                    Shown = _current;
                });
            }
        });
    }

    /// <summary>Whether work is going on, shown or not yet.</summary>
    public bool Working
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The work shown over the window; null when none is.</summary>
    public BusyWork? Shown
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How long timed work has left, by its rate over its latest reports; null until it has made enough of them.</summary>
    public TimeSpan? Remaining
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Left));
        }
    }

    /// <summary>What says how long the work has left; null while that is not known.</summary>
    public string? Left => Remaining is { } remaining ? Formats.Format(Formats.TimeLeft, Clock.Text(remaining)) : null;

    private void Estimate(BusyWork? work)
    {
        if (work is not { Timed: true, Done: { } done })
        {
            StopEstimating();
            return;
        }
        if (_reports is [.., var last] && done < last.Done)
        {
            StopEstimating();
        }
        var now = _ui.Now;
        _reports.Add((now, done));
        if (_reports.Count > Reports)
        {
            _reports.RemoveAt(0);
        }
        if (_reports.Count < Reports || _reports[^1].At - _reports[0].At is not { Ticks: > 0 } elapsed)
        {
            return;
        }
        var rate = (done - _reports[0].Done) / elapsed.TotalSeconds;
        var seconds = (1 - done) / rate;
        _estimate = rate > 0 && seconds < Longest.TotalSeconds ? (now, TimeSpan.FromSeconds(seconds)) : null;
        Remaining = _estimate?.Left;
        _ticking ??= _ui.SchedulePeriodic(Tick, () =>
            Remaining = _estimate is { } estimate ? TimeSpan.FromTicks(Math.Max(0, (estimate.Left - (_ui.Now - estimate.At)).Ticks)) : null);
    }

    private void StopEstimating()
    {
        _reports.Clear();
        _estimate = null;
        _ticking?.Dispose();
        _ticking = null;
        Remaining = null;
    }

    // each new kind of work once, not each step of how much is done
    private void LogChange(BusyWork? work)
    {
        if (_logged?.Text == work?.Text)
        {
            return;
        }
        var log = Log.For(WorkLog.Category);
        if (_logged is { } ended)
        {
            var elapsed = (long)Stopwatch.GetElapsedTime(ended.Started).TotalMilliseconds;
            log.Idle(ended.Text, elapsed);
        }
        if (work is not null)
        {
            log.Busy(work.Text);
        }
        _logged = work is null ? null : (work.Text, Stopwatch.GetTimestamp());
    }

    public void Dispose()
    {
        _pending?.Dispose();
        _ticking?.Dispose();
        _subscription.Dispose();
    }
}
