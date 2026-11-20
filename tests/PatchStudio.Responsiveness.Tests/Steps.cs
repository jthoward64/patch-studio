// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Runtime.CompilerServices;
using PatchStudio.Tests;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>Runs what a user does one step at a time, timing each until its result is on screen, with the UI thread watched throughout.</summary>
internal sealed class Steps(TimeSpan threshold, TimeSpan patience, TimeSpan settle) : IDisposable
{
    private readonly StallWatch _watch = new(threshold);
    private readonly List<StepTime> _done = [];

    /// <summary>The step running, or the last one run.</summary>
    public string Current => _watch.Step;

    /// <summary>Does it, waits until it shows, then lets the UI thread settle so late work is still counted against the step.</summary>
    /// <param name="name">What the user does, for the report.</param>
    /// <param name="act">Doing it.</param>
    /// <param name="ready">Its result is on screen.</param>
    /// <param name="state">What there was instead, for a timeout.</param>
    /// <param name="budget">How long it may take to show; longer fails the run.</param>
    public async Task Run(string name, Action act, Func<bool> ready, Func<string>? state = null, TimeSpan? budget = null)
    {
        _watch.Step = name;
        Mark();
        var (paused, full, cpu, allocated) = (GC.GetTotalPauseDuration(), GC.CollectionCount(2), ThreadSchedule.Read().Cpu, GC.GetAllocatedBytesForCurrentThread());
        var clock = Stopwatch.StartNew();
        act();
        if (budget is null)
        {
            await Ui.Until(ready, name, state, patience).ConfigureAwait(true);
        }
        else
        {
            await Closely(ready, name, state).ConfigureAwait(true);
        }
        var shown = clock.Elapsed;
        var settling = Stopwatch.StartNew();
        await Ui.Until(() => settling.Elapsed > settle, "the step to settle").ConfigureAwait(true);
        _done.Add(new StepTime(
            name, shown, GC.GetTotalPauseDuration() - paused, GC.CollectionCount(2) - full, ThreadSchedule.Read().Cpu - cpu, GC.GetAllocatedBytesForCurrentThread() - allocated));
        if (shown > budget)
        {
            throw new TimeoutException($"took {shown.TotalMilliseconds:F0} ms to show, over its {budget.Value.TotalMilliseconds:F0} ms");
        }
    }

    /// <param name="modlist">What was worked through.</param>
    /// <param name="failure">Why the run stopped early; null when every step ran.</param>
    public string Report(string modlist, string? failure)
    {
        using var self = Process.GetCurrentProcess();
        return ResponsivenessReport.Of(modlist, failure, self.PeakWorkingSet64, _done, _watch.Stalls());
    }

    public void Dispose() => _watch.Dispose();

    // looks a millisecond apart rather than ten, letting the dispatcher idle between so work it runs when idle still runs
    private async Task Closely(Func<bool> ready, string name, Func<string>? state)
    {
        var waited = Stopwatch.StartNew();
        while (!ready())
        {
            if (waited.Elapsed > patience)
            {
                throw new TimeoutException($"waiting for {name}{(state is null ? "" : $"; {state()}")}");
            }
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            await Task.Delay(1).ConfigureAwait(true);
        }
    }

    // busy long enough for a sampling trace to catch, so it can split the UI thread's time by step
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Mark()
    {
        var spin = Stopwatch.StartNew();
        while (spin.ElapsedMilliseconds < 5)
        {
            Thread.SpinWait(100);
        }
    }
}
