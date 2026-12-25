// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>The values of one kind of filter that a record has, or of one section of a kind.</summary>
/// <param name="Title">What the kind or section is called.</param>
/// <param name="Values">The values, one at least.</param>
internal sealed record RowFilterGroup(string Title, IReadOnlyList<FilterOffer> Values)
{
    /// <summary>Whether records with a value can be hidden rather than shown.</summary>
    public bool CanExclude => Values[0].Kind.Negatable;
}
