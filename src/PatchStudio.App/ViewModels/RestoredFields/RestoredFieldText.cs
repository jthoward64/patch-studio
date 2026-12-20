// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Regressions;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.RestoredFields;

/// <summary>The words for a field the Restored Fields picker lists, and for its values.</summary>
internal static class RestoredFieldText
{
    /// <summary>The field's name as the record inspector gives it; Mutagen's name for one it has none for.</summary>
    public static string Label(RestoreCandidate candidate) => candidate.Edit switch
    {
        RecordLink link => RecordLabels.Link(link),
        RecordField field => RecordLabels.Field(field),
        RecordList list => RecordLabels.List(list),
        RecordFlagKind flag => RecordLabels.Flag(flag),
        _ => candidate.Pick.Field,
    };

    /// <summary>A value as <see cref="RestoreCandidate"/> holds it.</summary>
    public static string Value(object? value) => value switch
    {
        null => Strings.RestoredFieldsEmpty,
        bool on => on ? Strings.RestoredFieldsOn : Strings.RestoredFieldsOff,
        FormKey form => form.ToString(),
        string text => text,
        IEnumerable list => list.Cast<object?>().ToList() is { Count: > 0 } items ? Punctuation.List(items.Select(Value)) : Strings.RestoredFieldsEmpty,
        IFormattable number => number.ToString(null, CultureInfo.CurrentCulture),
        _ => Strings.RestoredFieldsOwnValues,
    };

    /// <summary>A record by its EditorID and FormKey.</summary>
    public static string Record(RestoreCandidate candidate) =>
        candidate.EditorId is { Length: > 0 } editorId ? Formats.Format(Formats.RestoredFieldsRecord, editorId, candidate.Pick.Record) : candidate.Pick.Record.ToString();
}
