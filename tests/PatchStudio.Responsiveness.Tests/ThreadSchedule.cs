// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>A thread's time on a CPU and waiting to get one, from Linux's <c>schedstat</c> in nanoseconds.</summary>
/// <param name="Cpu">Time running, user and system.</param>
/// <param name="Queued">Time ready to run but waiting for a CPU.</param>
internal readonly record struct ThreadSchedule(TimeSpan Cpu, TimeSpan Queued)
{
    private const string CallingThread = "/proc/thread-self/schedstat";

    /// <returns>The <c>schedstat</c> file of the calling thread, readable from any thread.</returns>
    public static string File() => $"/proc/{new FileInfo("/proc/thread-self").LinkTarget}/schedstat";

    /// <returns>The calling thread's schedule so far.</returns>
    public static ThreadSchedule Read() => Read(CallingThread);

    /// <returns>The thread's schedule so far.</returns>
    /// <param name="file">The thread's <c>schedstat</c> file.</param>
    public static ThreadSchedule Read(string file)
    {
        var fields = System.IO.File.ReadAllText(file).Split(' ');
        return new(Nanoseconds(fields[0]), Nanoseconds(fields[1]));
    }

    public static ThreadSchedule operator -(ThreadSchedule after, ThreadSchedule before) => new(after.Cpu - before.Cpu, after.Queued - before.Queued);

    private static TimeSpan Nanoseconds(string field) => TimeSpan.FromTicks(long.Parse(field, CultureInfo.InvariantCulture) / 100);
}
