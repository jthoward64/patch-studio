// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

public static class EffectiveKeywords
{
    /// <summary>The editor IDs of a record's keywords once Edits apply, as frameworks that match keywords by name see them.</summary>
    /// <param name="effective">The record once runtime frameworks and Edits apply.</param>
    /// <param name="modlist">Names loaded keywords; runtime keywords carry their own names.</param>
    /// <param name="comparer">How the framework compares the names.</param>
    public static HashSet<string> EditorIds(EffectiveRecord effective, IModlistContext modlist, StringComparer comparer) =>
        effective.Keywords
            .Select(k => k switch
            {
                KeywordForm form => modlist.KeywordEditorId(form.FormKey),
                RuntimeKeyword runtime => runtime.EditorId,
                _ => null,
            })
            .OfType<string>()
            .ToHashSet(comparer);
}
