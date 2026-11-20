// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A filter typed into the search: the values it names, or why it names none.</summary>
/// <param name="Values">The values on offer it names, all of one kind; none with a problem.</param>
/// <param name="Negated">Whether it picks the records with none of them.</param>
/// <param name="Problem">Why it adds no chip; null when it adds one.</param>
internal sealed record TypedFilter(IReadOnlyList<FilterOffer> Values, bool Negated, string? Problem = null);
