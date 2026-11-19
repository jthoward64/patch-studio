// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;

namespace PatchStudio.Core.Logging;

/// <summary>What Core logs.</summary>
internal static partial class CoreLog
{
    [LoggerMessage(Level = LogLevel.Debug, Message = "{Stage} took {Elapsed} ms")]
    public static partial void StageTook(this ILogger logger, OpenStage stage, Since elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Opened the project in {Elapsed} ms")]
    public static partial void Opened(this ILogger logger, Since elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Opened {Count} patchers; {Failed} failed")]
    public static partial void PatchersOpened(this ILogger logger, int count, int failed);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Layer} read {Rules} rules with {Problems} problems")]
    public static partial void LayerRead(this ILogger logger, string layer, int rules, int problems);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Layer}: {Problem}")]
    public static partial void LayerProblem(this ILogger logger, string layer, string problem);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Replayed {Actions} actions into {Edits} Edits with {Problems} problems in {Elapsed} ms")]
    public static partial void Replayed(this ILogger logger, int actions, int edits, int problems, Since elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Exporting {Edits} Edits through {Writers} writers as {Name} to {Folder}")]
    public static partial void Exporting(this ILogger logger, int edits, int writers, string name, string folder);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Writer} wrote {Files} files with {Problems} problems in {Elapsed} ms")]
    public static partial void Wrote(this ILogger logger, string writer, int files, int problems, Since elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Exported {Files} files with {Problems} problems in {Elapsed} ms")]
    public static partial void Exported(this ILogger logger, int files, int problems, Since elapsed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Caller} caught a failure in third-party input or code")]
    public static partial void Caught(this ILogger logger, string caller, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load the patcher in {Folder}")]
    public static partial void PatcherLoadFailed(this ILogger logger, string folder);

    [LoggerMessage(Level = LogLevel.Information, Message = "Logging to {Path}")]
    public static partial void LoggingTo(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open a log file in {Folder}")]
    public static partial void LogFileFailed(this ILogger logger, string folder, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Doing: {Actions}")]
    public static partial void Doing(this ILogger logger, string actions);

    [LoggerMessage(Level = LogLevel.Information, Message = "Undoing")]
    public static partial void Undoing(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Redoing")]
    public static partial void Redoing(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Reading plugins only: {PluginsOnly}")]
    public static partial void ReadingPluginsOnly(this ILogger logger, bool pluginsOnly);
}
