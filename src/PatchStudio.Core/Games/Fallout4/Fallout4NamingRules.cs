// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Games.Fallout4;

/// <summary>Writes rule sets into an instance naming rule.</summary>
internal static class Fallout4NamingRules
{
    // the entry index FIS Sorter gives its tag entries
    private const ushort Index = 10000;

    /// <summary>Inserts one rule set per set number before the rule's own, each with its entries by order, then as given.</summary>
    public static void Prepend(IInstanceNamingRules rules, IReadOnlyList<(int Set, int Order, string Text, IReadOnlyList<FormKey> Keywords)> entries)
    {
        var sets = entries.GroupBy(e => e.Set).OrderBy(g => g.Key).Select(g => new InstanceNamingRuleSet
        {
            Names = [.. g.OrderBy(e => e.Order).Select(e => new InstanceNamingRule { Name = e.Text, Keywords = [.. e.Keywords.Select(k => new FormLink<IKeywordGetter>(k))], Index = Index })],
        });
        rules.RuleSets.InsertRange(0, sets);
    }
}
