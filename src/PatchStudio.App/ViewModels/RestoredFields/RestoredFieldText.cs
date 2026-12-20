// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records.Regressions;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.RestoredFields;

/// <summary>The words for a field the Restored Fields picker lists, and for its values.</summary>
internal static class RestoredFieldText
{
    public static string Label(RestoreCandidate candidate) => FieldNames.Of(candidate.Pick.Field);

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
