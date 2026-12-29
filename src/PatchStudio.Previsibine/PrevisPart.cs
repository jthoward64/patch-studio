// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>A static of a static collection.</summary>
/// <param name="Model">Its model, data-relative below <c>meshes\</c>.</param>
/// <param name="Swap">Its own material swap; the reference's or the collection's comes on top.</param>
/// <param name="Remap">Its model's colour remapping index.</param>
/// <param name="Placements">Where the collection has it.</param>
public sealed record PrevisPart(string Model, IReadOnlyList<PrevisSubstitution> Swap, float? Remap, IReadOnlyList<PrevisPlacement> Placements);
