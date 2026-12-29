// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>What DynDOLOD and xLODGen layers ask the user.</summary>
/// <param name="Program">Asks for its program; null when the user does not go on.</param>
internal sealed record LodQuestions(Interaction<Tools.ToolProgramViewModel, string?> Program)
{
    /// <summary>Asks how to make distant detail: true to use it.</summary>
    public Interaction<LodViewModel, bool> Settings { get; } = new();

    /// <summary>Asks how to make distant terrain: true to use it.</summary>
    public Interaction<TerrainViewModel, bool> Terrain { get; } = new();

    /// <summary>Asks how to make a grass cache: true to use it.</summary>
    public Interaction<GrassViewModel, bool> Grass { get; } = new();

    /// <summary>Asks how to make distant terrain, objects and grass: true to use it.</summary>
    public Interaction<EasyLodF4ViewModel, bool> EasyLodF4 { get; } = new();

    /// <summary>Asks how to make distant terrain, objects and trees: true to use it.</summary>
    public Interaction<LodliteViewModel, bool> Lodlite { get; } = new();

    /// <summary>Asks what to answer a message of the program's: the text of one of its buttons, null to stop.</summary>
    public Interaction<LodQuestion, string?> Message { get; } = new();
}
