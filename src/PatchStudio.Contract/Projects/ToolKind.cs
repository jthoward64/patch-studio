// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Projects;

/// <summary>A program outside PatchStudio that makes a layer of its own.</summary>
public enum ToolKind
{
    /// <summary>DynDOLOD, making distant object detail.</summary>
    DynDolod,

    /// <summary>A grass cache, made in game.</summary>
    GrassCache,

    /// <summary>xLODGen, making distant terrain.</summary>
    XLodGen,

    /// <summary>EasyLODF4, making distant terrain, objects and grass for Fallout 4.</summary>
    EasyLodF4,

    /// <summary>lodlite, making distant terrain, objects and trees for Skyrim.</summary>
    Lodlite,

    /// <summary>Pandora, patching behaviors.</summary>
    Pandora,

    /// <summary>PGPatcher, patching meshes for parallax and complex materials.</summary>
    PgPatcher,

    /// <summary>BodySlide, building outfits for the installed body.</summary>
    BodySlide,

    /// <summary>LipGenerator, making lip data for voice files.</summary>
    LipGenerator,

    /// <summary>xVASynth, making voice files for silent lines.</summary>
    XVaSynth,

    /// <summary>A program the user set up.</summary>
    Custom,

    /// <summary>previsibine, building precombines and previs.</summary>
    Previsibine,
}
