// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>What PGPatcher layers ask and tell the user.</summary>
/// <param name="Program">Asks for its program; null when the user does not go on.</param>
/// <param name="Notice">Tells of what was not patched.</param>
internal sealed record PgPatcherQuestions(Interaction<Tools.ToolProgramViewModel, string?> Program, Interaction<NoticeList, Unit> Notice)
{
    /// <summary>Asks how to patch: true to use it.</summary>
    public Interaction<PgPatcherViewModel, bool> Settings { get; } = new();
}
