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

    /// <summary>What a failed build says of it: the tool's failure behind it in words, else what was said.</summary>
    /// <param name="failed">The build's failure.</param>
    /// <param name="said">What was said of it; empty for nothing.</param>
    public static string Behind(Exception failed, string said) => failed.InnerException is ToolFailedException tool ? Of(tool) : said;
}
