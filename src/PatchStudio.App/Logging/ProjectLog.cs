// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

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

    [LoggerMessage(Level = LogLevel.Information, Message = "Project {Path} was left with unsaved runs; repaired: {Repaired}")]
    public static partial void Repair(this ILogger logger, string path, bool repaired);

    [LoggerMessage(Level = LogLevel.Information, Message = "Saved project to {Path}")]
    public static partial void Saved(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "New project on modlist {Modlist}; taking in installed rules: {TakeIn}")]
    public static partial void Created(this ILogger logger, string modlist, bool takeIn);

    [LoggerMessage(Level = LogLevel.Information, Message = "Unsaved changes to {Name}: {Answer}")]
    public static partial void Unsaved(this ILogger logger, string name, string answer);

    [LoggerMessage(Level = LogLevel.Information, Message = "Taking in {Groups} of {Offered} groups of rules")]
    public static partial void TakingIn(this ILogger logger, int groups, int offered);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not restore where the user left off in {Path}")]
    public static partial void NotRestored(this ILogger logger, string path, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Status: {Status}")]
    public static partial void Status(this ILogger logger, string status);

    [LoggerMessage(Level = LogLevel.Information, Message = "The project has {Count} problems")]
    public static partial void ProblemCount(this ILogger logger, int count);

    /// <param name="logger">The project's log.</param>
    /// <param name="name">The Recipe type's name.</param>
    /// <param name="id">Its ID.</param>
    /// <param name="version">Its version.</param>
    /// <param name="recordTypes">Each record's type.</param>
    /// <param name="settings">Its settings as a layer keeps them.</param>
    public static void RecipeRunning(this ILogger logger, string name, string id, string version, IEnumerable<string> recordTypes, IReadOnlyDictionary<string, object> settings)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.RecipeRunning(
                name, id, version, string.Join(", ", recordTypes.CountBy(t => t).OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key} {c.Value}")),
                string.Join(", ", settings.Select(s => $"{s.Key}={Setting(s.Value)}")));
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Running Recipe {Name} ({Id} {Version}) on {Records} with settings {Settings}")]
    private static partial void RecipeRunning(this ILogger logger, string name, string id, string version, string records, string settings);

    [LoggerMessage(Level = LogLevel.Information, Message = "Recipe {Name} changed {Changed} of {Asked} records, made {Made}; clashes: {Clashes}, meshes not read: {Problems}")]
    public static partial void RecipeRan(this ILogger logger, string name, int changed, int asked, int made, int clashes, int problems);

    // a kept setting, a table as its rows with cells apart by '|'
    private static string Setting(object kept) => kept is IReadOnlyList<TableRow> rows ? $"[{string.Join("; ", rows.Select(r => string.Join('|', r.Cells)))}]" : $"{kept}";

    [LoggerMessage(Level = LogLevel.Debug, Message = "Problem: {Problem}")]
    public static partial void Problem(this ILogger logger, string problem);
}
