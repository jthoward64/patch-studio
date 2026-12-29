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

    /// <summary>What TexGen made before is used again.</summary>
    TexturesKept,

    /// <summary>DynDOLOD is at work.</summary>
    Detail,

    /// <summary>xLODGen is at work.</summary>
    Terrain,

    /// <summary>FasterNGIO is at work.</summary>
    Grass,

    /// <summary>EasyLODF4 is at work.</summary>
    Distance,

    /// <summary>lodlite is at work.</summary>
    DistantSkyrim,

    /// <summary>The user has TexGen and DynDOLOD open.</summary>
    Open,

    /// <summary>The user has xLODGen open.</summary>
    TerrainOpen,

    /// <summary>Taking in what they made.</summary>
    Taking,
}
