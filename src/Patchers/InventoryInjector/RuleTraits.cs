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
    /// <returns>
    /// A Trait for each keyword a rule matches on, alone or as one of an <c>anyOf</c>'s, applying where the rule's other tests hold; a keyword several
    /// rules match on applies where any of them would, named as the first that shows something.
    /// </returns>
    public static IReadOnlyList<ITrait> Build(IReadOnlyList<InjectorRule> rules, IModlistContext modlist, string? missing)
    {
        var entries = new InventoryEntries(modlist);
        return
        [
            .. rules.SelectMany(rule => Keywords(rule).Select(keyword => (Keyword: keyword, Rule: rule, Types: Types(rule))))
            .Where(r => r.Types.Count > 0)
            .GroupBy(r => r.Keyword, StringComparer.Ordinal)
            .Select(g => (Keyword: g.Key, Form: modlist.FindKeyword(g.Key), Rules: g.ToList()))
            .Where(g => g.Form is not null)
            .Select(g => Trait(g.Keyword, g.Form!.Value, g.Rules, modlist, entries, missing)),
        ];
    }

    private static KeywordTrait Trait(
        string keyword, Mutagen.Bethesda.Plugins.FormKey form, List<(string Keyword, InjectorRule Rule, HashSet<string> Types)> rules, IModlistContext modlist, InventoryEntries entries,
        string? missing)
    {
        var named = rules.FirstOrDefault(r => Shows(r.Rule).Value is not null, rules[0]).Rule;
        var (category, shows) = Shows(named);
        var info = new TraitInfo(keyword, shows is string text ? Punctuation.Qualified(text, keyword) : keyword, Strings.FormatAdds(keyword, named.Name), category, Missing: missing);
        var tests = rules.Select(r => Others(r.Rule)).ToList();
        var only = tests.Any(t => t.Count == 0)
            ? null
            : new RecordTest(named.Name, record => entries.Of(record) is { } entry
                && tests.Any(t => t.All(m => m.Value.Match(entry, m.Key))));
        return new KeywordTrait(info, new KeywordForm(form), rules.SelectMany(r => r.Types).ToHashSet(StringComparer.Ordinal), [], modlist, only: only);
    }

    // the keywords any one of which makes the rule's keyword test pass
    private static IEnumerable<string> Keywords(InjectorRule rule) => rule.Matches.GetValueOrDefault("keywords") switch
    {
        KeywordMatch one => [one.Keyword],
        AnyOfMatch any when any.Matches.All(m => m is KeywordMatch) => any.Matches.Cast<KeywordMatch>().Select(m => m.Keyword),
        _ => [],
    };

    // the rule's tests beside its keyword and form type, which the Trait's records must pass
    private static List<KeyValuePair<string, IMatch>> Others(InjectorRule rule) => [.. rule.Matches.Where(m => m.Key is not ("keywords" or "formType"))];

    private static HashSet<string> Types(InjectorRule rule) => rule.FormTypes switch
    {
        null => [.. ItemTypes.ArmorAndWeapon],
        var set => [.. set.Contains(26) ? ["Armor"] : Array.Empty<string>(), .. set.Contains(41) ? ["Weapon"] : Array.Empty<string>()],
    };

    private static (string Category, object? Value) Shows(InjectorRule rule) =>
        Shown.Select(s => (s.Category, Value: rule.Data.GetValueOrDefault(s.Key))).FirstOrDefault(s => s.Value is not null, (Strings.CategoryOther, null));
}
