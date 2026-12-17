// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;

namespace PatchStudio.ViewModels.Models;

/// <summary>Which of a record's meshes was picked, by what it is rather than its file, so another record's like one can be picked.</summary>
internal sealed record MeshChoice(ModelPart Part, MaleFemaleGender? Sex, string? Race, int? Weight = null)
{
    public static MeshChoice Of(ModelFile file) => new(file.Part, file.Sex, file.Race, file.Weight);

    public bool Fits(ModelFile file) => file.Part == Part && file.Sex == Sex && file.Race == Race && file.Weight == Weight;
}
