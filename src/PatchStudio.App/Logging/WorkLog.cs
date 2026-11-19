// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Logging;

/// <summary>What the app logs of work it waits on and questions it asks.</summary>
internal static partial class WorkLog
{
    public const string Category = "Work";

    [LoggerMessage(Level = LogLevel.Information, Message = "Busy: {Work}")]
    public static partial void Busy(this ILogger logger, string work);

    [LoggerMessage(Level = LogLevel.Information, Message = "No longer busy, after {Work} for {Elapsed} ms")]
    public static partial void Idle(this ILogger logger, string work, long elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Asked {Question}: {Answer}")]
    public static partial void Asked(this ILogger logger, string question, bool answer);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not answer {Request}")]
    public static partial void RequestFailed(this ILogger logger, string request, Exception exception);
}
