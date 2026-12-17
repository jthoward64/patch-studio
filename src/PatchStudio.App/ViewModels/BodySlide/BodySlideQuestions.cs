// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>What BodySlide layers ask and tell the user.</summary>
/// <param name="Notice">Tells of outfits that were not built.</param>
internal sealed record BodySlideQuestions(Interaction<NoticeList, Unit> Notice)
{
    /// <summary>Asks what to build: true to use it.</summary>
    public Interaction<BodySlideViewModel, bool> Choices { get; } = new();

    /// <summary>Asks for BodySlide's program; null when the user does not go on.</summary>
    public Interaction<Unit, string?> Program { get; } = new();

    /// <summary>Asks for a folder for the built files; null when the user does not go on.</summary>
    public Interaction<Unit, string?> Folder { get; } = new();

    /// <summary>Asks whether to make a mod for the built files.</summary>
    public Interaction<Confirmation, bool> NewMod { get; } = new();
}
