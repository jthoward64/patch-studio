// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>RobCo Patcher's files and keys, as <c>object_*.cpp</c> in Zzyxz/RobCo-Patcher 3d1fe66 parse them.</summary>
internal static class RobCoFormat
{
    public const string Root = "F4SE/Plugins/RobCo_Patcher";
    public const string Settings = "F4SE/Plugins/RobCo_Patcher.ini";

    private static readonly Dictionary<string, RuleType> Types = new(StringComparer.Ordinal)
    {
        ["Armor"] = new("armor", "filterByArmors", "iEnableArmorPatching", true, true, true,
            Fields(("weight", RecordField.Weight), ("damageResist", RecordField.ArmorRating)), Excluded: "filterByArmorsExcluded", BipedSlots: true),
        ["Weapon"] = new("weapon", "filterByWeapons", "iEnableWeaponPatching", true, true, true,
            Fields(("weight", RecordField.Weight), ("value", RecordField.Value), ("attackDamage", RecordField.Damage)), Excluded: "filterByWeaponsExcluded"),
        ["Ammunition"] = new("ammo", "filterByAmmos", "iEnableAmmoPatching", true, false, true,
            Fields(("weight", RecordField.Weight), ("value", RecordField.Value), ("attackDamage", RecordField.Damage))),
        ["Ingestible"] = new("ingestible", "filterByAlchs", "iEnableIngestiblePatching", true, true, true,
            Fields(("weight", RecordField.Weight), ("value", RecordField.Value)), Excluded: "filterByAlchsExcluded"),
        ["MiscItem"] = new("misc", "filterByMiscs", "iEnableMiscPatching", true, true, true, Fields(("weight", RecordField.Weight), ("value", RecordField.Value))),
        ["Npc"] = new("npc", "filterByNpcs", "iEnableNPCPatching", true, true, true, Distribution: RuleDistribution.Npc),
        ["Race"] = new("race", "filterByRaces", "iEnableRacePatching", true, true),
        ["FormList"] = new("formList", "filterByFormLists", "iEnableFormlistPatching", FormList: true),
        ["LeveledItem"] = new("leveledList", "filterByLLs", "iEnableLeveledListPatching", Distribution: RuleDistribution.LeveledList),
        ["Container"] = new("leveledList", "filterByContainers", "iEnableLeveledListPatching", Distribution: RuleDistribution.Container),
    };

    // filter keys each item patcher parses; any other filter key it never reads
    private static readonly Dictionary<string, HashSet<string>> ParsedFilterKeys = new(StringComparer.Ordinal)
    {
        ["armor"] = Keys("filterByArmors", "filterByArmorsExcluded", "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded",
            "filterByBipedSlots", "filterByBipedSlotsOr", "filterByBipedSlotsExcluded", "filterByModNames"),
        ["weapon"] = Keys("filterByWeapons", "filterByFlagsExcluded", "filterByWeaponsExcluded", "filterByAmmos", "filterByKeywords",
            "filterByKeywordsOr", "filterByKeywordsExcluded", "filterByHasAmmoFromWeaponList", "filterByModNames"),
        ["ammo"] = Keys("filterByAmmos", "filterByNameContainsAnd", "filterByNameContainsOr", "filterByNameContainsExclude",
            "filterByWeightLessThan", "filterByModNames"),
        ["ingestible"] = Keys("filterByAlchs", "filterByAlchsExcluded", "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded",
            "filterByMgefs", "filterByMgefsOr", "filterByMgefsExcluded", "filterByType", "filterByModNames"),
        ["misc"] = Keys("filterByMiscs", "filterByHasComponent", "filterByHasNoComponent", "filterByKeywords", "filterByKeywordsOr",
            "filterByKeywordsExcluded", "filterByModNames"),
    };

    // only a tilde breaks fullName=~...~
    public static readonly RuleFormat Format = new(
        Root, Settings, "//", Types, i => $"{FormRefs.Pipe(i.Item)}~{i.Level}~{i.Count}~0", n => !n.Contains('~', StringComparison.Ordinal));

    public static IEnumerable<RuleType> All => Types.Values;

    public static RuleType? Of(string recordType) => Types.GetValueOrDefault(recordType);

    /// <summary>Whether the runtime layer reproduces this type's lines: items whose patchers match by form and keyword.</summary>
    public static bool Evaluated(RuleType type) => ParsedFilterKeys.ContainsKey(type.Folder);

    /// <summary>Whether RobCo Patcher's patcher for this type reads the filter key at all.</summary>
    public static bool ParsesFilter(RuleType type, string key) => ParsedFilterKeys.TryGetValue(type.Folder, out var keys) && keys.Contains(key);

    private static Dictionary<RecordField, string> Fields(params (string Key, RecordField Field)[] fields) => fields.ToDictionary(f => f.Field, f => f.Key);

    private static HashSet<string> Keys(params string[] keys) => new(keys, StringComparer.OrdinalIgnoreCase);
}
