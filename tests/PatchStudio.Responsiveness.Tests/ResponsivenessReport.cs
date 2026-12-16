// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;

namespace PatchStudio.Responsiveness.Tests;

internal static class ResponsivenessReport
{
    /// <returns>Each step's time to ready and its stalls, then every stall in order.</returns>
    /// <param name="modlist">What was worked through.</param>
    /// <param name="failure">Why the run stopped early; null when every step ran.</param>
    /// <param name="missed">The steps over their budget in every attempt.</param>
    /// <param name="peak">The process's largest working set, in bytes.</param>
    /// <param name="steps">The steps run, in order.</param>
    /// <param name="stalls">Every stall, in order.</param>
    public static string Of(string modlist, string? failure, IReadOnlyList<string> missed, long peak, IReadOnlyList<StepTime> steps, IReadOnlyList<Stall> stalls)
    {
        var text = new StringBuilder();
        Line(text, $"{modlist}");
        Line(text, string.Create(CultureInfo.InvariantCulture, $"peak working set {peak / (1024 * 1024)} MB, GC {(System.Runtime.GCSettings.IsServerGC ? "server" : "workstation")}"));
        if (failure is not null)
        {
            Line(text, $"stopped early: {failure}");
        }
        foreach (var step in missed)
        {
            Line(text, $"over budget: {step}");
        }
        Line(text, "");
        var heaps = steps.Any(s => s.Heap is not null);
        Line(text, $"{"step",-32} {"ready",9} {"stalls",7} {"longest",9} {"stalled",9} {"gc paused",10} {"gen2",5} {"ui cpu",9} {"ui alloc",9}{(heaps ? $" {"heap",9}" : "")}");
        foreach (var step in steps)
        {
            var own = stalls.Where(s => s.Step.Number == step.Step.Number).ToList();
            Line(text, $"{step.Step.Name,-32} {Ms(step.Ready),9} {own.Count,7} {Ms(own.Count == 0 ? TimeSpan.Zero : own.Max(s => s.Waited)),9} {Ms(Sum(own)),9} {Ms(step.GcPaused),10} {step.FullCollections,5} {Ms(step.UiCpu),9} {Mb(step.UiAllocated),9}{(heaps ? $" {Mb(step.Heap ?? 0),9}" : "")}");
        }
        Line(text, "");
        Line(text, "stalls, in order (sent, waited; meanwhile gc paused, ui thread running, ui thread waiting for a cpu):");
        foreach (var stall in stalls)
        {
            Line(text, $"  {Ms(stall.At),9} {Ms(stall.Waited),9} {Ms(stall.GcPaused),9} {Ms(stall.Ui.Cpu),9} {Ms(stall.Ui.Queued),9}  {stall.Step.Name}");
        }
        return text.ToString();
    }

    private static TimeSpan Sum(IEnumerable<Stall> stalls) => stalls.Aggregate(TimeSpan.Zero, (sum, s) => sum + s.Waited);

    private static string Ms(TimeSpan time) => string.Create(CultureInfo.InvariantCulture, $"{time.TotalMilliseconds:F0} ms");

    private static string Mb(long bytes) => string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024.0 * 1024):F0} MB");

    private static void Line(StringBuilder text, string line) => text.Append(line).Append('\n');
}
