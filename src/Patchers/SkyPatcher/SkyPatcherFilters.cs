// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>The filter keys each item folder's parse table holds, from the per-folder table of Zzyxz/SkyPatcher 48d1779.</summary>
internal static class SkyPatcherFilters
{
    private static readonly Dictionary<string, HashSet<string>> Parsed = new(StringComparer.Ordinal)
    {
        ["ammo"] = Keys("filterByAmmos", "filterByAmmosExcluded", "filterByWeightLessThan", "filterByKeywords", "filterByKeywordsOr",
            "filterByKeywordsExcluded", "filterByModNames", "filterByAlternateTextures", "filterByEditorIdContains", "filterByEditorIdContainsOr",
            "filterByEditorIdContainsExcluded", "restrictToBolts", "hasPlugins", "hasPluginsOr"),
        ["armor"] = Keys("filterByArmors", "filterByArmorsExcluded", "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded",
            "filterByBipedSlots", "filterByBipedSlotsOr", "filterByBipedSlotsExcluded", "filterByModNames", "filterByArmorTypes",
            "filterByArmorTypesExcluded", "filterByNameContains", "filterByNameContainsOr", "filterByNameContainsExcluded",
            "filterByEditorIdContains", "filterByEditorIdContainsOr", "filterByEditorIdContainsExcluded", "filterByArmorAddons",
            "filterByArmorAddonsOr", "filterByArmorAddonsExcluded", "hasPlugins", "hasPluginsOr", "restrictToKeywords", "restrictToBipedSlots"),
        ["book"] = Keys("filterByBooks", "filterByBooksExcluded", "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded",
            "filterBySpellKeywordsOr", "filterByEditorIdContains", "filterByEditorIdContainsOr", "filterByEditorIdContainsExcluded",
            "filterByFlags", "filterByAlternateTextures", "filterByModNames", "filterByCastingPerk"),
        ["ingestible"] = Keys("filterByAlchs", "filterByAlchsExcluded", "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded",
            "filterByMgefs", "filterByMgefsOr", "filterByMgefsExcluded", "filterByEditorIdContains", "filterByEditorIdContainsOr",
            "filterByEditorIdContainsExcluded", "filterByType", "filterByModNames", "filterByAlternateTextures"),
        ["ingredient"] = Keys("filterByIngs", "filterByIngsExcluded", "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded",
            "filterByMgefs", "filterByMgefsOr", "filterByMgefsExcluded", "filterByType", "filterByModNames", "filterByAlternateTextures"),
        ["misc"] = Keys("filterByMiscs", "filterByMiscsExcluded", "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded",
            "filterByModNames", "filterByAlternateTextures", "filterByEditorIdContains", "filterByEditorIdContainsOr", "filterByEditorIdContainsExcluded"),
        ["scroll"] = Keys("filterByScrolls", "filterByScrollsExcluded", "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded",
            "filterByMgefs", "filterByMgefsOr", "filterByMgefsExcluded", "filterByType", "filterByModNames", "filterByAlternateTextures",
            "filterByEditorIdContains", "filterByEditorIdContainsOr", "filterByEditorIdContainsExcluded", "filterByMinimumSkillLevel",
            "restrictToCastingType", "restrictToSchool"),
        ["soulGem"] = Keys("filterBySoulGems", "filterBySoulGemsExcluded", "filterByModNames", "filterByAlternateTextures"),
        ["weapon"] = Keys("filterByWeapons", "filterBySkills", "restrictToFlags", "restrictToSkills", "filterByWeaponsExcluded",
            "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded", "filterByEditorIdContains", "filterByEditorIdContainsOr",
            "filterByEditorIdContainsExcluded", "filterByNameContains", "filterByNameContainsOr", "filterByNameContainsExcluded",
            "filterByModNames", "filterByAnimationTypeOr", "hasPlugins", "hasPluginsOr", "filterByFirstPersonModelOr"),
    };

    // what this reproduction evaluates, besides each folder's own form keys
    private static readonly HashSet<string> Evaluated = Keys(
        "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded", "filterByEditorIdContains", "filterByEditorIdContainsOr",
        "filterByEditorIdContainsExcluded", "filterByNameContains", "filterByNameContainsOr", "filterByNameContainsExcluded",
        "filterByModNames", "hasPlugins", "hasPluginsOr");

    public static bool IsItemFolder(string folder) => Parsed.ContainsKey(folder);

    /// <summary>Whether the folder's patcher reads the key as a filter.</summary>
    public static bool Parses(string folder, string key) => Parsed.TryGetValue(folder, out var keys) && keys.Contains(key);

    /// <summary>Whether this reproduction evaluates a filter key the folder reads.</summary>
    public static bool Reproduces(string filter, string key) =>
        Evaluated.Contains(key) || key.Equals(filter, StringComparison.OrdinalIgnoreCase) || key.Equals(filter + "Excluded", StringComparison.OrdinalIgnoreCase);

    private static HashSet<string> Keys(params string[] keys) => new(keys, StringComparer.OrdinalIgnoreCase);
}
