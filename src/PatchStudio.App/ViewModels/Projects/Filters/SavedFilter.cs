// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>The record list's chips kept under a name, to apply in any project.</summary>
internal sealed record SavedFilter(string Name, IReadOnlyList<SavedChip> Chips);

/// <param name="Kind">The kind's <see cref="FilterKind.Id"/>.</param>
/// <param name="Negated">Whether it takes the records with none of its values.</param>
/// <param name="Values">Its values, in the order added.</param>
internal sealed record SavedChip(string Kind, bool Negated, IReadOnlyList<SavedValue> Values);

/// <param name="Key">The value's key as text, the same in every project that has the value.</param>
/// <param name="Name">What the value was called, said of it where a project lacks it.</param>
internal sealed record SavedValue(string Key, string Name);
