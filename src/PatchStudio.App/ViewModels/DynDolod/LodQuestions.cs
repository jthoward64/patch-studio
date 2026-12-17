// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>What DynDOLOD layers ask the user.</summary>
/// <param name="Program">Asks for its program; null when the user does not go on.</param>
internal sealed record LodQuestions(Interaction<Tools.ToolProgramViewModel, string?> Program)
{
    /// <summary>Asks how to make distant detail: true to use it.</summary>
    public Interaction<LodViewModel, bool> Settings { get; } = new();

    /// <summary>Asks what to answer a message of the program's: the text of one of its buttons, null to stop.</summary>
    public Interaction<LodQuestion, string?> Message { get; } = new();
}
