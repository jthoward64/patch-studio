// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.Core.Modlists.Sources;

/// <summary>Where a modlist reads its data from; read afresh on every open.</summary>
public closed record ModlistSource
{
    public abstract DataSource Open();

    /// <returns>The game, or null when the source cannot say which.</returns>
    public abstract GameRelease? ReadGame();
}
