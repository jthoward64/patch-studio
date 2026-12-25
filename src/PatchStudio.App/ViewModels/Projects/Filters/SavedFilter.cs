// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>The record list's chips kept under a name, to apply in any project.</summary>
/// <param name="Name">What it is saved as.</param>
/// <param name="Chips">The chips, in the order added.</param>
/// <param name="Group">Whether records sharing meshes show as one row.</param>
/// <param name="Textures">Whether sharing meshes asks their texture overrides to match too.</param>
internal sealed record SavedFilter(string Name, IReadOnlyList<SavedChip> Chips, bool Group = false, bool Textures = false);

/// <param name="Kind">The kind's <see cref="FilterKind.Id"/>.</param>
/// <param name="Negated">Whether it takes the records with none of its values.</param>
/// <param name="Values">Its values, in the order added.</param>
/// <param name="All">Whether it takes the records with all of its values rather than any.</param>
internal sealed record SavedChip(string Kind, bool Negated, IReadOnlyList<SavedValue> Values, bool All = false);

/// <param name="Key">The value's key as text, the same in every project that has the value.</param>
/// <param name="Name">What the value was called, said of it where a project lacks it.</param>
internal sealed record SavedValue(string Key, string Name);
