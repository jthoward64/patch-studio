// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using PatchStudio.Core.Logging;
using PatchStudio.Logging;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The work that holds up the window: input is held at once, and the work shown once it has gone on a moment, so quick work does not flash it.</summary>
internal sealed class BusyOverlay : ReactiveObject, IDisposable
{
    /// <summary>How long work goes on before it is shown.</summary>
    public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(200);

    private readonly IDisposable _subscription;
    private BusyWork? _current;
    private (string Text, long Started)? _logged;
    private IDisposable? _pending;

    /// <param name="work">The work going on, null for none.</param>
    /// <param name="scheduler">Where it is shown and timed; the UI thread when null.</param>
    public BusyOverlay(IObservable<BusyWork?> work, IScheduler? scheduler = null)
    {
        var ui = scheduler ?? RxSchedulers.MainThreadScheduler;
        _subscription = work.ObserveOn(ui).Subscribe(w =>
        {
            _current = w;
            Working = w is not null;
            LogChange(w);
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
        _subscription.Dispose();
    }
}
