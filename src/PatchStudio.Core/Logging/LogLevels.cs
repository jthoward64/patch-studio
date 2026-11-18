// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

/// <summary>How much PatchStudio logs: <c>PATCHSTUDIO_LOG</c> names a level, such as <c>debug</c> or <c>none</c>.</summary>
public static class LogLevels
{
    public const string Variable = "PATCHSTUDIO_LOG";

    /// <param name="value">The variable's value; null when it is not set.</param>
    /// <param name="debugBuild">Whether this is a debug build, which logs at <see cref="LogLevel.Debug"/> unless told otherwise.</param>
    /// <returns>The level; <see cref="LogLevel.None"/> in a release build unless the variable names another.</returns>
    public static LogLevel From(string? value, bool debugBuild) =>
        Enum.TryParse<LogLevel>(value, ignoreCase: true, out var level) && Enum.IsDefined(level) ? level
        : debugBuild ? LogLevel.Debug
        : LogLevel.None;
}
