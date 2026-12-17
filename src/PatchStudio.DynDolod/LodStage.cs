// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>What a run is at.</summary>
public enum LodStage
{
    /// <summary>Getting the programs and their folders ready.</summary>
    Preparing,

    /// <summary>TexGen is at work.</summary>
    Textures,

    /// <summary>DynDOLOD is at work.</summary>
    Detail,

    /// <summary>The user has them open.</summary>
    Open,

    /// <summary>Taking in what they made.</summary>
    Taking,
}
