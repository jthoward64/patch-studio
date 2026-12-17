// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.PgPatcher;

/// <summary>What a run is at.</summary>
public enum PatchStage
{
    /// <summary>Building the outfits it needs.</summary>
    Outfits,

    /// <summary>Getting PGPatcher and its folders ready.</summary>
    Preparing,

    /// <summary>PGPatcher is at work.</summary>
    Patching,

    /// <summary>Taking in what it made.</summary>
    Taking,
}
