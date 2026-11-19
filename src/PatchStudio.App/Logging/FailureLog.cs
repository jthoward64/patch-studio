// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Logging;

/// <summary>What the app logs of failures, shown or not.</summary>
internal static partial class FailureLog
{
    public const string Category = "Failures";

    [LoggerMessage(Level = LogLevel.Warning, Message = "Showing a failure: {Message}")]
    public static partial void Shown(this ILogger logger, string message, Exception exception);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Unhandled on the UI thread")]
    public static partial void UnhandledOnUi(this ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Unhandled; ending the app: {Ending}")]
    public static partial void Unhandled(this ILogger logger, bool ending, Exception? exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "A task failed and nothing waited for it")]
    public static partial void Unobserved(this ILogger logger, Exception exception);
}
