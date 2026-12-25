// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A value the record list can be narrowed by.</summary>
/// <param name="kind">Its kind.</param>
/// <param name="name">As <see cref="FilterOffer"/> takes it.</param>
/// <param name="key">As <see cref="FilterOffer"/> takes it.</param>
/// <param name="test">Picks the rows with it.</param>
/// <param name="tip">More about it.</param>
/// <param name="terms">As <see cref="FilterOffer"/> takes it.</param>
/// <param name="section">As <see cref="FilterOffer"/> takes it.</param>
/// <param name="counted">As <see cref="FilterOffer"/> takes it.</param>
internal sealed class RecordOffer(
    FilterKind kind, string name, object key, IRowTest test, string? tip = null, IReadOnlyList<string>? terms = null, string? section = null, bool counted = true)
    : FilterOffer(kind, name, key, tip, terms, section, counted)
{
    public IRowTest Test => test;

    /// <returns>The same value, its rows picked by another test.</returns>
    public RecordOffer With(IRowTest other) => new(Kind, Name, Key, other, Tip, Terms, Section, Counted);

    /// <summary>A saved value standing in for one not on offer, matching no record.</summary>
    /// <param name="kind">The kind the saved filter named it under.</param>
    /// <param name="saved">What the saved filter kept of it.</param>
    /// <param name="missing">Whether its kind's values were read and it was not among them; else they are still to be read.</param>
    public static RecordOffer Placeholder(FilterKind kind, SavedValue saved, bool missing) =>
        new(kind, saved.Name, saved, NoRows.Instance) { Saved = saved, IsMissing = missing };

    private sealed class NoRows : IRowTest
    {
        public static readonly NoRows Instance = new();

        public bool Ready(FilterScope scope) => true;

        public Task<Func<RecordRowViewModel, bool?>> Prepare(FilterScope scope, CancellationToken cancel) => Task.FromResult<Func<RecordRowViewModel, bool?>>(_ => false);
    }
}
