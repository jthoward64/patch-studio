// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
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

    /// <summary>How many reports timed work makes before how long it has left is told.</summary>
    public const int Reports = 3;

    /// <summary>How far back timed work's pace is averaged; older pace counts for less the further back it is.</summary>
    public static readonly TimeSpan Smoothing = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan Longest = TimeSpan.FromDays(1);

    private readonly IScheduler _ui;
    private readonly IDisposable _subscription;
    private (DateTimeOffset At, double Done)? _last;
    private double _rate;
    private int _count;
    private (DateTimeOffset At, TimeSpan Left)? _estimate;
    private IDisposable? _ticking;
    private IDisposable? _counting;
    private BusyWork? _current;
    private (string Text, long Started)? _logged;
    private IDisposable? _pending;
    private readonly LogFold _fold;

    /// <param name="work">The work going on, null for none.</param>
    /// <param name="scheduler">Where it is shown and timed; the UI thread when null.</param>
    /// <param name="fold">Whether a log is unfolded; the app's own when null.</param>
    public BusyOverlay(IObservable<BusyWork?> work, IScheduler? scheduler = null, LogFold? fold = null)
    {
        var ui = _ui = scheduler ?? RxSchedulers.MainThreadScheduler;
        _fold = fold ?? LogFold.App;
        _subscription = work.ObserveOn(ui).Subscribe(w =>
        {
            _current = w;
            Working = w is not null;
            ShowLog(w?.Log);
            LogChange(w);
            Estimate(w);
            Count(w);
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

    /// <summary>What the programs of the work going on say as they go; null for work that runs none.</summary>
    public ToolLogView? Log
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>How long timed work has left, by its pace averaged over time; null until it has made enough reports.</summary>
    public TimeSpan? Remaining
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Time));
        }
    }

    /// <summary>How long counted work has run, from the first of it in a row; null for other work.</summary>
    public TimeSpan? Ran
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Time));
        }
    }

    /// <summary>What says how long the work has left, or for counted work while that is not known how long it has run; null otherwise.</summary>
    public string? Time => Remaining is { } remaining ? Formats.Format(Formats.TimeLeft, Clock.Text(remaining))
        : Ran is { } ran ? Formats.Format(Formats.TimeElapsed, Clock.Text(ran))
        : null;

    private void ShowLog(PatchStudio.Tools.ToolLog? log)
    {
        if (ReferenceEquals(log, Log?.Source))
        {
            return;
        }
        Log?.Dispose();
        Log = log is null ? null : new ToolLogView(log, _fold, _ui);
    }

    private void Count(BusyWork? work)
    {
        if (work is not { Counted: true })
        {
            _counting?.Dispose();
            _counting = null;
            Ran = null;
            return;
        }
        if (_counting is not null)
        {
            return;
        }
        var started = _ui.Now;
        Ran = TimeSpan.Zero;
        _counting = _ui.SchedulePeriodic(Tick, () => Ran = _ui.Now - started);
    }

    private void Estimate(BusyWork? work)
    {
        if (work is not { Timed: true, Done: { } done })
        {
            StopEstimating();
            return;
        }
        if (_last is { } previous && done < previous.Done)
        {
            StopEstimating();
        }
        var now = _ui.Now;
        if (_last is not { } last)
        {
            _last = (now, done);
            _count = 1;
            return;
        }
        // a report at the same moment as the last is read as part of the next interval
        if (now - last.At is not { Ticks: > 0 } elapsed)
        {
            return;
        }
        var pace = (done - last.Done) / elapsed.TotalSeconds;
        _rate = _count == 1 ? pace : _rate + ((1 - Math.Exp(-(elapsed / Smoothing))) * (pace - _rate));
        _last = (now, done);
        _count++;
        if (_count < Reports)
        {
            return;
        }
        var seconds = (1 - done) / _rate;
        _estimate = _rate > 0 && seconds < Longest.TotalSeconds ? (now, TimeSpan.FromSeconds(seconds)) : null;
        Remaining = _estimate?.Left;
        _ticking ??= _ui.SchedulePeriodic(Tick, () =>
            Remaining = _estimate is { } estimate ? TimeSpan.FromTicks(Math.Max(0, (estimate.Left - (_ui.Now - estimate.At)).Ticks)) : null);
    }

    private void StopEstimating()
    {
        _last = null;
        _rate = 0;
        _count = 0;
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
        var log = Core.Logging.Log.For(WorkLog.Category);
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
        _counting?.Dispose();
        _subscription.Dispose();
        Log?.Dispose();
    }
}
