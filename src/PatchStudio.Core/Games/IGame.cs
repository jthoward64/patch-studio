// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Games;

/// <summary>What Core knows of one game's record shapes; a game is supported by implementing this in its own folder and listing it in <see cref="KnownGames"/>.</summary>
internal interface IGame
{
    GameCategory Category { get; }

    /// <summary>Reads what Edits change from the game's records.</summary>
    IRecordReader Reader { get; }

    /// <summary>Writes Edits into the game's records.</summary>
    IRecordMutator Mutator { get; }

    /// <summary>Whether the record is one of the game's.</summary>
    bool Owns(IMajorRecordGetter record);
}
