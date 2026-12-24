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

    [LoggerMessage(Level = LogLevel.Debug, Message = "Replayed {Actions} actions into Edits on {Records} records, {Changed} of them changed, with {Problems} problems in {Elapsed} ms")]
    public static partial void Replayed(this ILogger logger, int actions, int records, int changed, int problems, Since elapsed);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Frameworks read {Edits} Edits of framework layers again in {Elapsed} ms")]
    public static partial void FrameworksRebuilt(this ILogger logger, int edits, Since elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Exporting {Edits} Edits through {Writers} writers as {Name}")]
    public static partial void Exporting(this ILogger logger, int edits, int writers, string name);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Writer} wrote {Files} files with {Problems} problems in {Elapsed} ms")]
    public static partial void Wrote(this ILogger logger, string writer, int files, int problems, Since elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Exported {Files} files with {Problems} problems in {Elapsed} ms")]
    public static partial void Exported(this ILogger logger, int files, int problems, Since elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Export problem: {Problem}")]
    public static partial void ExportProblem(this ILogger logger, Contract.Problem problem);

    [LoggerMessage(Level = LogLevel.Information, Message = "Export problems: {Count} {Kind}")]
    public static partial void ExportProblems(this ILogger logger, int count, string kind);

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

    [LoggerMessage(Level = LogLevel.Debug, Message = "Read {Path}")]
    public static partial void FileRead(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Trace, Message = "Looked for {Path}, which is not there")]
    public static partial void FileMissing(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Trace, Message = "Checked for {Path}: {Exists}")]
    public static partial void FileChecked(this ILogger logger, string path, bool exists);

    [LoggerMessage(Level = LogLevel.Trace, Message = "Listed the files under {Folder}")]
    public static partial void FilesListed(this ILogger logger, string folder);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Patcher} opened in {Elapsed} ms offering {Traits} Traits, {Recipes} Recipes, {Writers} writers, {Previews} previews and {Importers} importers")]
    public static partial void PatcherOpened(this ILogger logger, string patcher, Since elapsed, int traits, int recipes, int writers, int previews, int importers);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Patcher} does not apply: {Reason}")]
    public static partial void PatcherClosed(this ILogger logger, string patcher, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Patcher} failed to open: {Problem}")]
    public static partial void PatcherFailed(this ILogger logger, string patcher, Contract.Problem problem);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Patcher} read {Layers} runtime layers in {Elapsed} ms")]
    public static partial void LayersOpened(this ILogger logger, string patcher, int layers, Since elapsed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Patcher} failed reading its runtime layers: {Problem}")]
    public static partial void LayersFailed(this ILogger logger, string patcher, Contract.Problem problem);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Release} data: {Layers} layers with {Mods} mods, {Loose} loose files, {Active} of {Plugins} plugins active, {Archives} archives holding {Archived} files")]
    public static partial void DataLoaded(this ILogger logger, Mutagen.Bethesda.GameRelease release, int layers, int mods, int loose, int active, int plugins, int archives, int archived);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Left {Plugin} out of the load order: {Problem}")]
    public static partial void PluginDropped(this ILogger logger, string plugin, Contract.PluginProblem? problem);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the archive {Path}")]
    public static partial void ArchiveUnreadable(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Found {Installs} game installs and {Modlists} modlists in {Elapsed} ms")]
    public static partial void Discovered(this ILogger logger, int installs, int modlists, Since elapsed);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Found {Source}")]
    public static partial void DiscoveredModlist(this ILogger logger, Modlists.Sources.ModlistSource source);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Read {Path}")]
    public static partial void DocumentRead(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Read {Path}, written by a newer version, as read only")]
    public static partial void DocumentFromNewer(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read {Path}: {Problem}")]
    public static partial void DocumentUnreadable(this ILogger logger, string path, Contract.Problem problem);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not remove all of {Folder}")]
    public static partial void FolderLeft(this ILogger logger, string folder, Exception exception);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Wrote {Path}")]
    public static partial void DocumentWritten(this ILogger logger, string path);
}
