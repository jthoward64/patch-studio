// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>A field a winning override puts back, which a Restored Fields layer can give back.</summary>
/// <param name="Pick">The record and field.</param>
/// <param name="RecordType">The record's type's name, such as <c>Cell</c>.</param>
/// <param name="EditorId">The winning version's EditorID.</param>
/// <param name="Winner">The plugin whose version wins.</param>
/// <param name="Setter">The last plugin below it that changed the field on purpose.</param>
/// <param name="Tagged">Whether the setter carries Wrye Bash's tag for the field, or no tag covers it.</param>
/// <param name="Edit">The edit that names the field, a <c>RecordLink</c>, <c>RecordField</c>, <c>RecordList</c> or <c>RecordFlagKind</c>; null where none does.</param>
/// <param name="Now">The winner's value: a FormKey for a link, null when empty, a list of such for a list, a bool for a flag.</param>
/// <param name="Restored">The value given back, in the same form.</param>
public sealed record RestoreCandidate(FieldPick Pick, string RecordType, string? EditorId, ModKey Winner, ModKey Setter, bool Tagged, Enum? Edit, object? Now, object? Restored)
{
    /// <summary>Every field the modlist's winning overrides put back, by record and field.</summary>
    /// <param name="data">The modlist's data.</param>
    public static IReadOnlyList<RestoreCandidate> Of(GameData data) =>
    [
        .. RegressionScan.Of(data).SelectMany(r => r.Fields.Select(f => new RestoreCandidate(
            new(r.Record, f.Field.Name), r.Kind.RecordType, r.Won.EditorID, r.Winner, f.Setter, f.Tagged, f.Edit, f.Field.Value(r.Won), f.Field.Value(f.Source)))),
    ];
}
