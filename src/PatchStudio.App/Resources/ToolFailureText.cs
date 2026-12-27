// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.Resources;

/// <summary>Words for why a tool did not run, or not to the end.</summary>
internal static class ToolFailureText
{
    public static string Of(ToolFailedException failed) => failed.Failure switch
    {
        ToolFailure.Told => failed.Message,
        ToolFailure.Gone => Formats.Format(Formats.ToolGone, [.. failed.Named]),
        ToolFailure.ExitCode => Formats.Format(Formats.ToolExitCode, [.. failed.Named]),
        ToolFailure.DidNotStart => Formats.Format(Formats.ToolDidNotStart, [.. failed.Named]),
        ToolFailure.EndedEarly => Strings.ToolEndedEarly,
        ToolFailure.NotInstalled => Formats.Format(Formats.ToolNotInstalled, [.. failed.Named]),
        ToolFailure.WineNotReady => Strings.ToolWineNotReady,
        ToolFailure.WineEnded => Strings.ToolWineEnded,
        ToolFailure.FolderMoved => Formats.Format(Formats.ToolFolderMoved, [.. failed.Named]),
        ToolFailure.NoSdk => Strings.ToolNoSdk,
        ToolFailure.BuildFailed => Formats.Format(Formats.ToolBuildFailed, [.. failed.Named]),
        ToolFailure.WhichProject => Formats.Format(Formats.ToolWhichProject, [.. failed.Named]),
        ToolFailure.NoGit => Strings.ToolNoGit,
        ToolFailure.GitFailed => Formats.Format(Formats.ToolGitFailed, [.. failed.Named]),
        _ => throw new ArgumentOutOfRangeException(nameof(failed), failed.Failure, null),
    };

    /// <returns>What failed, with the tool's failure behind it in words, else what was said of it.</returns>
    /// <param name="what">What failed.</param>
    /// <param name="failed">The run's failure.</param>
    public static string Behind(string what, RunFailedException failed) =>
        (failed.InnerException is ToolFailedException tool ? Of(tool) : failed.Said) is { Length: > 0 } why ? Punctuation.Labeled(what, why) : what;
}
