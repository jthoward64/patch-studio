// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Resources;

/// <summary>Spans of time as a clock reads them.</summary>
internal static class Clock
{
    /// <returns>The span to the next whole second up, as <c>m:ss</c>, or <c>h:mm:ss</c> from an hour.</returns>
    public static string Text(TimeSpan span)
    {
        var whole = TimeSpan.FromSeconds(Math.Ceiling(span.TotalSeconds));
        return whole.TotalHours >= 1
            ? string.Create(CultureInfo.InvariantCulture, $@"{(long)whole.TotalHours}:{whole:mm\:ss}")
            : whole.ToString(@"m\:ss", CultureInfo.InvariantCulture);
    }
}
