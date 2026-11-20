// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a record list is narrowed to.</summary>
/// <param name="Search">Text a row's names, IDs or plugins hold; empty for any.</param>
/// <param name="Chips">Whether a row passes every filter chip.</param>
internal sealed record RecordFilter(string Search, Func<RecordRowViewModel, bool> Chips)
{
    /// <summary>Whether the row shows: a stack shows as its lead when any of its records matches.</summary>
    public bool Shows(RecordRowViewModel row) => row.StackedUnder is null && (Matches(row) || row.Stacked.Any(Matches));

    private bool Matches(RecordRowViewModel row) => (Search.Length == 0 || row.Matches(Search)) && Chips(row);
}
