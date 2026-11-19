// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Logging;

/// <summary>What the app logs of the project the window shows and what it says of it.</summary>
internal static partial class ProjectLog
{
    public const string Category = "Project";

    [LoggerMessage(Level = LogLevel.Information, Message = "Showing project {Name} on modlist {Modlist} from {Path}; read only: {ReadOnly}")]
    public static partial void Shown(this ILogger logger, string name, string? modlist, string? path, bool readOnly);

    [LoggerMessage(Level = LogLevel.Information, Message = "Closed project {Name}")]
    public static partial void Closed(this ILogger logger, string name);

    [LoggerMessage(Level = LogLevel.Information, Message = "Opening project {Path}")]
    public static partial void Opening(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Saved project to {Path}")]
    public static partial void Saved(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "New project on modlist {Modlist}; plugins only: {PluginsOnly}; taking in installed rules: {TakeIn}")]
    public static partial void Created(this ILogger logger, string modlist, bool pluginsOnly, bool takeIn);

    [LoggerMessage(Level = LogLevel.Information, Message = "Unsaved changes to {Name}: {Answer}")]
    public static partial void Unsaved(this ILogger logger, string name, string answer);

    [LoggerMessage(Level = LogLevel.Information, Message = "Taking in {Groups} of {Offered} groups of rules")]
    public static partial void TakingIn(this ILogger logger, int groups, int offered);

    [LoggerMessage(Level = LogLevel.Information, Message = "Status: {Status}")]
    public static partial void Status(this ILogger logger, string status);

    [LoggerMessage(Level = LogLevel.Information, Message = "The project has {Count} problems")]
    public static partial void ProblemCount(this ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Problem: {Problem}")]
    public static partial void Problem(this ILogger logger, string problem);
}
