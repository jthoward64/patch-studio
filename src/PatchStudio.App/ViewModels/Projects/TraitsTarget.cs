// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Records of a kind to show the Traits of.</summary>
/// <param name="Rows">The records, all listed as one type.</param>
internal sealed record TraitsTarget(IReadOnlyList<RecordRowViewModel> Rows)
{
    /// <summary>The type the records were listed as; null with none.</summary>
    public RecordKind? Kind => Rows is [var first, ..] ? first.Kind : null;

    /// <summary>Whether records of several types were picked, which no Traits are shown for.</summary>
    public bool SeveralTypes { get; private init; }

    /// <summary>Every record picked, of whatever types.</summary>
    public IReadOnlyList<RecordRowViewModel> Picked { get; private init; } = Rows;

    /// <summary>Whether it is of the same records, whatever they hold.</summary>
    public bool SameRecords(TraitsTarget other) =>
        Kind?.Name == other.Kind?.Name && Rows.Select(r => r.Record.FormKey).SequenceEqual(other.Rows.Select(r => r.Record.FormKey));

    /// <summary>The records picked, none when they are of several types.</summary>
    public static TraitsTarget Of(IReadOnlyList<RecordRowViewModel> rows) =>
        rows.Select(r => r.Kind.Name).Distinct(StringComparer.Ordinal).Skip(1).Any() ? new([]) { SeveralTypes = true, Picked = rows } : new(rows);
}
