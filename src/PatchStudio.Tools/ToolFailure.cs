// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>Why a tool did not run, or not to the end.</summary>
public enum ToolFailure
{
    /// <summary>The message is the tool's or the system's own.</summary>
    Told,

    /// <summary>The program is not at its path, which is named.</summary>
    Gone,

    /// <summary>It ended with an exit code, which is named.</summary>
    ExitCode,

    /// <summary>The program named did not start.</summary>
    DidNotStart,

    /// <summary>It ended before it answered.</summary>
    EndedEarly,

    /// <summary>The Flatpak named is not installed.</summary>
    NotInstalled,

    /// <summary>Wine could not be set up.</summary>
    WineNotReady,

    /// <summary>Wine ended before every program ran.</summary>
    WineEnded,

    /// <summary>A folder of the user's, named, is moved out of the user folder to the second named, so programs would use the user's own.</summary>
    FolderMoved,

    /// <summary>There is no .NET SDK.</summary>
    NoSdk,

    /// <summary>The project named did not build.</summary>
    BuildFailed,

    /// <summary>Which project of the folder named is the patcher's cannot be told; the second named is how many it has.</summary>
    WhichProject,

    /// <summary>There is no git.</summary>
    NoGit,

    /// <summary>The git command named failed.</summary>
    GitFailed,
}
