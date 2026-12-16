// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis;

/// <summary>An instance naming rule's rule sets as Edits leave it: the sets they add, in order, before the rule's own.</summary>
internal static class FisNamingSets
{
    /// <summary>Each set's entries in order, each with the keywords an item needs all of; none for a record that is no naming rule.</summary>
    public static IReadOnlyList<IReadOnlyList<NamingRuleName>> Of(IRecordContext rule) => rule.NamingRuleSets ?? [];

    /// <summary>A set's first entry the item carries every keyword of; null for none.</summary>
    public static NamingRuleName? First(IReadOnlyList<NamingRuleName> set, IRecordContext item)
    {
        for (var i = 0; i < set.Count; i++)
        {
            if (CarriesAll(item, set[i].Keywords))
            {
                return set[i];
            }
        }
        return null;
    }

    private static bool CarriesAll(IRecordContext item, IReadOnlyList<KeywordRef> keywords)
    {
        for (var i = 0; i < keywords.Count; i++)
        {
            if (!Carries(item, keywords[i]))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Whether an item carries a keyword an entry needs.</summary>
    public static bool Carries(IRecordContext item, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => item.Keywords.Contains(form.FormKey),
        RuntimeKeyword runtime => item.HasKeyword(runtime.EditorId),
        _ => false,
    };
}
