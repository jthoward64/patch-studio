// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a record list is narrowed to.</summary>
/// <param name="Search">Text a row's names, IDs or plugins hold; empty for any.</param>
/// <param name="Chips">Whether a row passes every filter chip; null when a roll the game makes decides it.</param>
/// <param name="Keeps">Whether a row shows all the same, matching or not.</param>
internal sealed record RecordFilter(string Search, Func<RecordRowViewModel, bool?> Chips, Func<RecordRowViewModel, bool> Keeps)
{
    /// <summary>Whether the row shows: a stack shows as its lead when any of its records matches.</summary>
    public bool Shows(RecordRowViewModel row)
    {
        var verdict = Verdict(row);
        row.Rolled = verdict is null;
        row.Unmatched = verdict == false && row.StackedUnder is null && Keeps(row);
        return verdict != false || row.Unmatched;
    }

    private bool? Verdict(RecordRowViewModel row) => row.StackedUnder is not null ? false : row.Stacked.Aggregate(Matches(row), (any, r) => any == true ? any : any | Matches(r));

    private bool? Matches(RecordRowViewModel row) => Search.Length > 0 && !row.Matches(Search) ? false : Chips(row);
}
