// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Globalization;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>The records links name in a load order, as Complex Sorter reads them: the winning record, by its short name and editor ID.</summary>
internal sealed class CsLinks(IModlistContext modlist)
{
    private readonly ConcurrentDictionary<(FormKey Form, Type Target), CsRecord?> _records = new();

    /// <summary>The record as the rules read it; null for a type Fallout 4 does not have.</summary>
    public CsRecord? For(IRecordContext record) => CsRecordTypes.Signature(record.RecordType) is { } signature ? new CsRecord(record, signature, this) : null;

    /// <summary>The winning record a link names; null when the load order has none of the types it may name.</summary>
    /// <param name="form">The form it names.</param>
    /// <param name="target">The getter type of the records it may name.</param>
    public CsRecord? Record(FormKey form, Type target) =>
        _records.GetOrAdd((form, target), key => CsRecordTypes.Of(key.Target).Select(t => modlist.Record(key.Form, t)).OfType<IRecordContext>().FirstOrDefault() is { } found
            ? For(found)
            : null);

    public string? EditorId(FormKey form, Type target) =>
        target == typeof(IKeywordGetter) ? modlist.KeywordEditorId(form) : Record(form, target)?.Context.EditorId;

    /// <summary>
    /// xEdit's name for a record as a link to it reads: <c>EDID "FULL" [SIG:XXXXXXXX]</c> with its runtime form ID, which only a form of the
    /// game's own masters has outside the game; past them the load order byte reads <c>??</c>.
    /// </summary>
    public string ShortName(CsRecord record)
    {
        var form = record.Context.FormKey;
        var id = FormRefs.RuntimeId(form, modlist) is { } runtime
            ? runtime.ToString("X8", CultureInfo.InvariantCulture)
            : "??" + (form.ID & 0xFFFFFFu).ToString("X6", CultureInfo.InvariantCulture);
        List<string> parts =
        [
            .. record.Context.EditorId is { Length: > 0 } editorId ? [editorId] : Array.Empty<string>(),
            .. record.FullName is { Length: > 0 } name ? ['"' + name.Replace("\"", "\"\"", StringComparison.Ordinal) + '"'] : Array.Empty<string>(),
            $"[{record.Signature}:{id}]",
        ];
        return string.Join(' ', parts);
    }
}
