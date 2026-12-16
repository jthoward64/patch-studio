// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using PatchStudio.Tests;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>Runs what a user does one step at a time, timing each until its result is on screen, with the UI thread watched throughout.</summary>
/// <param name="threshold">How long the UI thread may not answer before it counts as a stall.</param>
/// <param name="patience">How long a step may take to show before the run fails.</param>
/// <param name="settle">How long after showing a step's late work still counts against it.</param>
/// <param name="heap">Whether each step ends with a full collection to read the live heap, which the next step's times then do not carry.</param>
internal sealed class Steps(TimeSpan threshold, TimeSpan patience, TimeSpan settle, bool heap = false) : IDisposable
{
    private readonly StallWatch _watch = new(threshold);
    private readonly List<StepTime> _done = [];
    private readonly List<string> _missed = [];
    private readonly List<string> _blocking = [];

    /// <summary>The steps that went over their budget in every attempt, each saying what each attempt took.</summary>
    public IReadOnlyList<string> Missed => _missed;

    /// <summary>The step running, or the last one run.</summary>
    public string Current => _watch.Step.Name;

    /// <summary>Does it, waits until it shows, then lets the UI thread settle so late work is still counted against the step.</summary>
    /// <param name="name">What the user does, for the report.</param>
    /// <param name="act">Doing it.</param>
    /// <param name="ready">Its result is on screen.</param>
    /// <param name="state">What there was instead, for a timeout.</param>
    public Task Run(string name, Action act, Func<bool> ready, Func<string>? state = null) => Time(name, act, ready, state, closely: false);

    /// <summary>
    /// Does it up to <paramref name="tries"/> times until one attempt shows within <paramref name="budget"/>, each
    /// attempt its own row in the report; when every attempt is over it, notes it in <see cref="Missed"/> and goes on.
    /// </summary>
    /// <param name="name">What the user does, for the report.</param>
    /// <param name="act">Doing it.</param>
    /// <param name="ready">Its result is on screen.</param>
    /// <param name="again">Puts things back as they were before it, between attempts.</param>
    /// <param name="budget">How long it may take to show.</param>
    /// <param name="tries">How many attempts it gets.</param>
    public async Task Gated(string name, Action act, Func<bool> ready, Func<Task> again, TimeSpan budget, int tries)
    {
        List<TimeSpan> taken = [];
        for (var attempt = 1; attempt <= tries; attempt++)
        {
            if (attempt > 1)
            {
                await again().ConfigureAwait(true);
            }
            var shown = await Time(attempt == 1 ? name : $"{name}, try {attempt}", act, ready, null, closely: true).ConfigureAwait(true);
            taken.Add(shown);
            if (shown <= budget)
            {
                return;
            }
        }
        _missed.Add(string.Create(
            CultureInfo.InvariantCulture,
            $"{name}: took {string.Join(", ", taken.Select(t => $"{t.TotalMilliseconds:F0}"))} ms to show in {tries} tries, each over its {budget.TotalMilliseconds:F0} ms"));
    }

    private async Task<TimeSpan> Time(string name, Action act, Func<bool> ready, Func<string>? state, bool closely)
    {
        var step = new StepName(_watch.Step.Number + 1, name);
        _watch.Step = step;
        Mark();
        var blocking = GC.GetGCMemoryInfo(GCKind.FullBlocking).Index;
        var (paused, full, cpu, allocated) = (GC.GetTotalPauseDuration(), GC.CollectionCount(2), ThreadSchedule.Read().Cpu, GC.GetAllocatedBytesForCurrentThread());
        var clock = Stopwatch.StartNew();
        act();
        if (closely)
        {
            await Closely(ready, name, state).ConfigureAwait(true);
        }
        else
        {
            await Ui.Until(ready, name, state, patience).ConfigureAwait(true);
        }
        var shown = clock.Elapsed;
        var settling = Stopwatch.StartNew();
        await Ui.Until(() => settling.Elapsed > settle, "the step to settle").ConfigureAwait(true);
        if (GC.GetGCMemoryInfo(GCKind.FullBlocking) is { } last && last.Index != blocking)
        {
            _blocking.Add(Blocking(name, last));
        }
        _done.Add(new StepTime(
            step, shown, GC.GetTotalPauseDuration() - paused, GC.CollectionCount(2) - full, ThreadSchedule.Read().Cpu - cpu, GC.GetAllocatedBytesForCurrentThread() - allocated,
            heap ? Live() : null));
        if (heap)
        {
            Dump(_done.Count, name);
        }
        return shown;
    }

    // the last full blocking collection a step ran: what it collected, how long it paused, and how full the heap and memory were
    private static string Blocking(string step, GCMemoryInfo info)
    {
        static long Mb(long bytes) => bytes / (1024 * 1024);
        var pause = info.PauseDurations.ToArray().Aggregate(TimeSpan.Zero, (sum, p) => sum + p);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"  {step}: gen {info.Generation}, {(info.Compacted ? "compacting" : "sweeping")}, paused {pause.TotalMilliseconds:F0} ms, heap {Mb(info.HeapSizeBytes)} MB, promoted {Mb(info.PromotedBytes)} MB, fragmented {Mb(info.FragmentedBytes)} MB, memory load {Mb(info.MemoryLoadBytes)} of {Mb(info.TotalAvailableMemoryBytes)} MB (high {Mb(info.HighMemoryLoadThresholdBytes)} MB), committed {Mb(info.TotalCommittedBytes)} MB");
    }

    // a gcdump of the process after the steps PATCHSTUDIO_RESPONSIVENESS_GCDUMPS names, comma separated, into the report folder
    private static void Dump(int number, string step)
    {
        if (Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS_GCDUMPS") is not { Length: > 0 } wanted
            || !wanted.Split(',').Any(w => string.Equals(w.Trim(), step.Trim(), StringComparison.Ordinal))
            || Environment.GetEnvironmentVariable("PATCHSTUDIO_GCDUMP_TOOL") is not { Length: > 0 } tool)
        {
            return;
        }
        var file = Path.Combine(Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS")!, string.Create(CultureInfo.InvariantCulture, $"{number:D3}-{step.Trim().Replace(' ', '-')}.gcdump"));
        using var collect = Process.Start(new ProcessStartInfo(tool, ["collect", "-p", Environment.ProcessId.ToString(CultureInfo.InvariantCulture), "-o", file]) { RedirectStandardOutput = true })!;
        collect.StandardOutput.ReadToEnd();
        collect.WaitForExit();
    }

    private static long Live()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return GC.GetTotalMemory(false);
    }

    /// <param name="modlist">What was worked through.</param>
    /// <param name="failure">Why the run stopped early; null when every step ran.</param>
    public string Report(string modlist, string? failure)
    {
        using var self = Process.GetCurrentProcess();
        return ResponsivenessReport.Of(modlist, failure, _missed, self.PeakWorkingSet64, _done, _watch.Stalls()) + Blockings();
    }

    private string Blockings()
    {
        var text = new System.Text.StringBuilder("\nfull blocking collections, the last of each step that ran one:\n");
        foreach (var line in _blocking)
        {
            text.Append(line).Append('\n');
        }
        return text.ToString();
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
