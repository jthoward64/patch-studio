// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

public static class KeywordSources
{
    /// <summary>A record's keywords once the Edits that target it apply, in order, each with what put it there.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="edits">Edits with their origins; those targeting other records are skipped.</param>
    /// <param name="modlist">Names keywords and finds those named by editor ID.</param>
    /// <returns>
    /// Its plugin's keywords by editor ID, then those Edits add in their order; one an Edit took off stays, marked. Nothing for a record type
    /// without keywords.
    /// </returns>
    public static IReadOnlyList<RecordKeyword> Of(IRecordContext record, IEnumerable<AppliedEdit> edits, IModlistContext modlist)
    {
        if (Records.RecordKeywords.Of(record.Record) is null)
        {
            return [];
        }
        List<RecordKeyword> keywords =
        [
            .. record.Keywords.Select(k => new RecordKeyword(k, modlist.KeywordEditorId(k))).OrderBy(k => k.EditorId ?? k.Form.ToString(), StringComparer.OrdinalIgnoreCase),
        ];
        foreach (var applied in edits.Where(e => e.Edit.Target == record.FormKey))
        {
            switch (applied.Edit.Change)
            {
                case AddKeyword add when Resolve(add.Keyword, modlist) is var added && !keywords.Any(k => k.Held && k.Is(added)):
                    keywords.RemoveAll(k => k.Is(added));
                    keywords.Add(added with { By = applied.Origin });
                    break;
                case RemoveKeyword remove when Resolve(remove.Keyword, modlist) is var removed:
                    for (var i = 0; i < keywords.Count; i++)
                    {
                        if (keywords[i].Held && keywords[i].Is(removed))
                        {
                            keywords[i] = keywords[i] with { RemovedBy = applied.Origin };
                        }
                    }
                    break;
                default:
                    break;
            }
        }
        return keywords;
    }

    private static RecordKeyword Resolve(KeywordRef keyword, IModlistContext modlist) => keyword switch
    {
        KeywordForm form => new RecordKeyword(form.FormKey, modlist.KeywordEditorId(form.FormKey)),
        RuntimeKeyword runtime => new RecordKeyword(modlist.FindKeyword(runtime.EditorId), runtime.EditorId),
        _ => throw new System.Diagnostics.UnreachableException(),
    };
}
