// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core;

/// <summary>The steps opening a project goes through, in order.</summary>
public enum OpenStage
{
    /// <summary>Listing every file the mods put in the data folder.</summary>
    ScanningFiles,

    /// <summary>Working out which plugins load, in what order.</summary>
    ReadingLoadOrder,

    /// <summary>Listing what the loaded archives hold.</summary>
    IndexingArchives,

    /// <summary>Finding the record types the game has and reading its keywords.</summary>
    ReadingRecordTypes,

    /// <summary>Opening each patcher over the modlist.</summary>
    OpeningPatchers,

    /// <summary>Applying the project's actions.</summary>
    Replaying,
}
