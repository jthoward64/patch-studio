// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract.Rules;

/// <summary>Changes made to every record a filter matches: a line of a framework's file, or the project's own.</summary>
/// <param name="Filter">Which records.</param>
/// <param name="Changes">What it does to each, in order.</param>
/// <param name="Source">The installed line it was read from; null for the project's own.</param>
public sealed record Rule(RuleFilter Filter, IReadOnlyList<Change> Changes, RuleSource? Source = null)
{
    /// <summary>A rule changing one record only.</summary>
    public static Rule For(Edit edit) => new(new FormIs(edit.Target), [edit.Change]);

    /// <summary>The Edits the rule makes to the record: none when it does not match, null when that cannot be told.</summary>
    /// <param name="record">The record as the rules before this one leave it.</param>
    /// <param name="modlist">Resolves keywords' editor IDs.</param>
    public IReadOnlyList<Edit>? EditsFor(IRecordContext record, IModlistContext modlist) => Filter.Matches(record, modlist) switch
    {
        true => [.. Changes.Select(c => new Edit(record.FormKey, c))],
        false => [],
        null => null,
    };

    /// <inheritdoc/>
    public bool Equals(Rule? other) =>
        other is not null && Filter == other.Filter && Changes.SequenceEqual(other.Changes) && Source == other.Source;

    /// <inheritdoc/>
    public override int GetHashCode() => Changes.Aggregate(HashCode.Combine(Filter, Source), (hash, change) => HashCode.Combine(hash, change));
}
