// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>A Trait for each keyword a rule matches on alone, for armor or weapons: adding the keyword makes the rule apply.</summary>
internal static class RuleTraits
{
    // what a rule shows in the menu, which names its Trait and the subsection it is listed in, most telling first
    private static readonly (string Key, string Category)[] Shown =
        [("subTypeDisplay", Strings.CategoryItemType), ("materialDisplay", Strings.CategoryMaterial), ("weightClassDisplay", Strings.CategoryWeightClass), ("iconLabel", Strings.CategoryIcon)];

    /// <summary>A subsection for each thing the rules show, in the order of <see cref="Shown"/>, the long ones as lists.</summary>
    public static TraitNode Layout(IEnumerable<ITrait> traits) =>
        KeywordLayout.Build(traits.OrderBy(t => Array.FindIndex(Shown, s => s.Category == t.Info.Category) is var i and >= 0 ? i : Shown.Length)) with { Help = Strings.Help };

    /// <param name="rules">The installed mods' rules.</param>
    /// <param name="modlist">Where the keywords they match are found.</param>
    /// <param name="missing">What of the framework the load order lacks, by name; null when it has it all.</param>
    public static IReadOnlyList<ITrait> Build(IReadOnlyList<InjectorRule> rules, IModlistContext modlist, string? missing)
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
            var (category, shows) = Shown.Select(s => (s.Category, Value: rule.Data.GetValueOrDefault(s.Key))).FirstOrDefault(s => s.Value is not null, (Strings.CategoryOther, null));
            var info = new TraitInfo(
                keyword.Keyword,
                shows is string text ? Punctuation.Qualified(text, keyword.Keyword) : keyword.Keyword,
                Strings.FormatAdds(keyword.Keyword, rule.Name),
                category,
                Missing: missing);
            traits[keyword.Keyword] = new KeywordTrait(info, new KeywordForm(form), types, [], modlist);
        }
        return [.. traits.Values];
    }
}
