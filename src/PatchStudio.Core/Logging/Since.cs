// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Globalization;

namespace PatchStudio.Core.Logging;

/// <summary>Milliseconds since a <see cref="Stopwatch.GetTimestamp"/>, worked out only when a log entry is written.</summary>
internal readonly record struct Since(long Started)
{
    public static Since Now() => new(Stopwatch.GetTimestamp());

    public override string ToString() => ((long)Stopwatch.GetElapsedTime(Started).TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
}
