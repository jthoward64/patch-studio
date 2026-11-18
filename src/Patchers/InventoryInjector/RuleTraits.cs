// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>A Trait for each keyword a rule matches on alone, for armor or weapons: adding the keyword makes the rule apply.</summary>
internal static class RuleTraits
{
    public static IReadOnlyList<ITrait> Build(IReadOnlyList<InjectorRule> rules, IModlistContext modlist)
    {
        var traits = new Dictionary<string, ITrait>(StringComparer.Ordinal);
        foreach (var rule in rules)
        {
            if (rule.Matches.GetValueOrDefault("keywords") is not KeywordMatch keyword
                || rule.Matches.Keys.Any(k => k is not ("keywords" or "formType"))
                || modlist.FindKeyword(keyword.Keyword) is not { } form)
            {
                continue;
            }
            var types = rule.FormTypes switch
            {
                null => ItemTypes.ArmorAndWeapon,
                var set => new HashSet<string>([.. set.Contains(26) ? ["Armor"] : Array.Empty<string>(), .. set.Contains(41) ? ["Weapon"] : Array.Empty<string>()]),
            };
            if (types.Count == 0)
            {
                continue;
            }
            var shows = rule.Data.GetValueOrDefault("subTypeDisplay") ?? rule.Data.GetValueOrDefault("materialDisplay")
                ?? rule.Data.GetValueOrDefault("weightClassDisplay") ?? rule.Data.GetValueOrDefault("iconLabel");
            var info = new TraitInfo(
                keyword.Keyword,
                shows is string text ? $"{text} ({keyword.Keyword})" : keyword.Keyword,
                $"Adds {keyword.Keyword}, which {rule.Name} matches.",
                "InventoryInjector");
            traits[keyword.Keyword] = new KeywordTrait(info, new KeywordForm(form), types, []);
        }
        return [.. traits.Values];
    }
}
