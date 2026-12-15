// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Avalonia.Threading;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>
/// Pings the UI thread from a thread of its own every few milliseconds, at the dispatcher's highest priority, and keeps
/// every ping that waited longer than a threshold as a stall of the step running when it was sent.
/// </summary>
internal sealed class StallWatch : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(10);

    private readonly TimeSpan _threshold;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly CancellationTokenSource _stop = new();
    private readonly Lock _lock = new();
    private readonly List<Stall> _stalls = [];
    private readonly Thread _thread;
    private volatile StepName _step = new(0, "before the first step");

    public StallWatch(TimeSpan threshold)
    {
        _threshold = threshold;
        _thread = new Thread(Watch) { IsBackground = true, Name = "StallWatch" };
        _thread.Start();
    }

    /// <summary>Time since the watch started, the clock stalls are placed on.</summary>
    public TimeSpan Now => _clock.Elapsed;

    /// <summary>The step stalls from now on belong to.</summary>
    public StepName Step
    {
        get => _step;
        set => _step = value;
    }

    /// <returns>Every stall so far, in the order the pings were sent.</returns>
    public IReadOnlyList<Stall> Stalls()
    {
        lock (_lock)
        {
            return [.. _stalls];
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _thread.Join();
        _stop.Dispose();
    }

    private void Watch()
    {
        string ui;
        try
        {
            ui = Dispatcher.UIThread.InvokeAsync(ThreadSchedule.File, DispatcherPriority.Send).GetTask().WaitAsync(_stop.Token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        while (!_stop.IsCancellationRequested)
        {
            var (step, sent, paused, schedule) = (_step, _clock.Elapsed, GC.GetTotalPauseDuration(), ThreadSchedule.Read(ui));
            try
            {
                Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Send).GetTask().Wait(_stop.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            var waited = _clock.Elapsed - sent;
            if (waited > _threshold)
            {
                lock (_lock)
                {
                    _stalls.Add(new Stall(step, sent, waited, GC.GetTotalPauseDuration() - paused, ThreadSchedule.Read(ui) - schedule));
                }
            }
            _stop.Token.WaitHandle.WaitOne(Interval);
        }
    }
}
