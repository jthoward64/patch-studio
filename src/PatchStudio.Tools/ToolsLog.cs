// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Tools;

/// <summary>What the tools log.</summary>
internal static partial class ToolsLog
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "The mounted folder's helper: {Line}")]
    public static partial void HelperTold(this ILogger logger, string line);
}
