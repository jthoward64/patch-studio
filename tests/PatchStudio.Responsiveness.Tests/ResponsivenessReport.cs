// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;

namespace PatchStudio.Responsiveness.Tests;

internal static class ResponsivenessReport
{
    /// <returns>Each step's time to ready and its stalls, then every stall in order.</returns>
    public static string Of(string modlist, string? failure, IReadOnlyList<StepTime> steps, IReadOnlyList<Stall> stalls)
    {
        var text = new StringBuilder();
        Line(text, $"{modlist}");
        if (failure is not null)
        {
            Line(text, $"stopped early: {failure}");
        }
        Line(text, "");
        Line(text, $"{"step",-32} {"ready",9} {"stalls",7} {"longest",9} {"stalled",9}");
        foreach (var step in steps)
        {
            var own = stalls.Where(s => s.Step == step.Step).ToList();
            Line(text, $"{step.Step,-32} {Ms(step.Ready),9} {own.Count,7} {Ms(own.Count == 0 ? TimeSpan.Zero : own.Max(s => s.Waited)),9} {Ms(Sum(own)),9}");
        }
        Line(text, "");
        Line(text, "stalls, in order:");
        foreach (var stall in stalls)
        {
            Line(text, $"  {Ms(stall.At),9} {Ms(stall.Waited),9}  {stall.Step}");
        }
        return text.ToString();
    }

    private static TimeSpan Sum(IEnumerable<Stall> stalls) => stalls.Aggregate(TimeSpan.Zero, (sum, s) => sum + s.Waited);

    private static string Ms(TimeSpan time) => string.Create(CultureInfo.InvariantCulture, $"{time.TotalMilliseconds:F0} ms");

    private static void Line(StringBuilder text, string line) => text.Append(line).Append('\n');
}
