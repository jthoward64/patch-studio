// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using System.Reactive.Linq;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The work the window is shaded for: shown once it has gone on a moment, so quick work does not flash it.</summary>
internal sealed class BusyOverlay : ReactiveObject, IDisposable
{
    /// <summary>How long work goes on before it is shown.</summary>
    public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(300);

    private readonly IDisposable _subscription;
    private BusyWork? _current;
    private IDisposable? _pending;

    /// <param name="work">The work going on, null for none.</param>
    /// <param name="scheduler">Where it is shown and timed; the UI thread when null.</param>
    public BusyOverlay(IObservable<BusyWork?> work, IScheduler? scheduler = null)
    {
        var ui = scheduler ?? RxSchedulers.MainThreadScheduler;
        _subscription = work.ObserveOn(ui).Subscribe(w =>
        {
            _current = w;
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

    /// <summary>The work shown over the window; null when none is.</summary>
    public BusyWork? Shown
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public void Dispose()
    {
        _pending?.Dispose();
        _subscription.Dispose();
    }
}
