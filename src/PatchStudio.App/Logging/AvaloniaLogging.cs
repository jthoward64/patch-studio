// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Logging;

namespace PatchStudio.Logging;

internal static class AvaloniaLogging
{
    /// <summary>Sends what Avalonia logs to PatchStudio's log, from platform setup on.</summary>
    public static AppBuilder LogToPatchStudio(this AppBuilder builder)
    {
        Logger.Sink = new AvaloniaLogSink();
        return builder;
    }
}
