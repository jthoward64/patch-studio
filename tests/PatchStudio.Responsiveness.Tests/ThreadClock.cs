// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>The calling thread's CPU time, user and system, from Linux's <c>/proc/thread-self/stat</c> in 10ms ticks.</summary>
internal static class ThreadClock
{
    private const int TicksPerSecond = 100;

    public static TimeSpan Cpu()
    {
        var stat = File.ReadAllText("/proc/thread-self/stat");
        // the command name in parentheses may hold spaces; utime and stime are the 12th and 13th fields after it
        var fields = stat[(stat.LastIndexOf(')', StringComparison.Ordinal) + 2)..].Split(' ');
        var ticks = long.Parse(fields[11], CultureInfo.InvariantCulture) + long.Parse(fields[12], CultureInfo.InvariantCulture);
        return TimeSpan.FromSeconds((double)ticks / TicksPerSecond);
    }
}
