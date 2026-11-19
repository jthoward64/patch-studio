// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a record list is narrowed to.</summary>
/// <param name="Search">Text a row's names, IDs or plugins hold; empty for any.</param>
/// <param name="ChangedOnly">Only rows the project changes.</param>
/// <param name="Plugin">Only records that plugin adds; null for any.</param>
/// <param name="Outfit">Only records the outfit holds; null for any.</param>
/// <param name="Meshes">Only these records, built from the same meshes; null for any.</param>
/// <param name="Flags">Only rows with one of these flags; empty for any.</param>
/// <param name="Include">Only rows with one of these biped slots; empty for any.</param>
/// <param name="Exclude">No rows with one of these biped slots.</param>
/// <param name="Race">Only rows that race can wear, or with <paramref name="Lacking"/> only those it cannot; null for any.</param>
/// <param name="Lacking">Whether <paramref name="Race"/> picks the rows without it.</param>
/// <param name="ChangedBy">Only these records, which a runtime framework changes; null for any.</param>
internal sealed record RecordFilter(
    string Search, bool ChangedOnly, ModKey? Plugin, OutfitGroup? Outfit, IReadOnlySet<FormKey>? Meshes, IReadOnlySet<FlagKind> Flags,
    IReadOnlySet<int> Include, IReadOnlySet<int> Exclude, FormKey? Race, bool Lacking, IReadOnlySet<FormKey>? ChangedBy)
{
    /// <summary>Whether the row shows: a stack shows as its lead when any of its records matches.</summary>
    public bool Shows(RecordRowViewModel row) => row.StackedUnder is null && (Matches(row) || row.Stacked.Any(Matches));

    private bool Matches(RecordRowViewModel row) =>
        (Search.Length == 0 || row.Matches(Search))
        && (Meshes is null || Meshes.Contains(row.Record.FormKey))
        && (ChangedBy is null || ChangedBy.Contains(row.Record.FormKey))
        && (!ChangedOnly || row.Edited)
        && (Flags.Count == 0 || Flags.Contains(row.Flag))
        && (Include.Count == 0 || (row.BipedSlots?.Overlaps(Include) ?? false))
        && (Exclude.Count == 0 || !(row.BipedSlots?.Overlaps(Exclude) ?? false))
        && (Race is not { } wanted || (row.Races?.Contains(wanted) ?? false) != Lacking)
        && (Plugin is not { } only || row.Record.Origin == only)
        && (Outfit is not { } group || group.Items.Contains(row.Record.FormKey));
}
