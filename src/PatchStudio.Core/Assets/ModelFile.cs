// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Assets;

/// <param name="Label">Which model, such as "Female, Armor addon IronCuirassAA".</param>
/// <param name="Path">Relative to the data folder, such as <c>Meshes/armor/iron/cuirass_1.nif</c>.</param>
/// <param name="Skeleton">The skeleton the game wears the model on, relative to the data folder; null when none is known.</param>
/// <param name="Sex">Whom an armor addon's model is for; null for a model worn by neither, such as a ground model.</param>
public sealed record ModelFile(string Label, string Path, string? Skeleton = null, MaleFemaleGender? Sex = null)
{
    /// <summary>Meshes drawn with it in the same space, relative to the data folder, such as the mods a power armor piece is built from.</summary>
    public IReadOnlyList<string> Attachments { get; init; } = [];
}
