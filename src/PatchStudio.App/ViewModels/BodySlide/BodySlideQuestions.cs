// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>What BodySlide layers ask and tell the user.</summary>
/// <param name="Program">Asks for its program; null when the user does not go on.</param>
/// <param name="Notice">Tells of outfits that were not built.</param>
internal sealed record BodySlideQuestions(Interaction<Tools.ToolProgramViewModel, string?> Program, Interaction<NoticeList, Unit> Notice)
{
    /// <summary>Asks what to build: true to use it.</summary>
    public Interaction<BodySlideViewModel, bool> Choices { get; } = new();
}
