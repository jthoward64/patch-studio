// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.RobCo;

internal enum RobCoDistribution
{
    None,
    LeveledList,
    Container,
    Npc,
}

/// <summary>How RobCo Patcher patches one record type: its folder, filter key and the actions it parses.</summary>
/// <param name="Folder">The folder under <c>RobCo_Patcher</c>.</param>
/// <param name="Filter">The key naming records by form.</param>
/// <param name="Switch">The <c>[Patcher]</c> switch in <c>RobCo_Patcher.ini</c> that enables the folder; off when missing.</param>
/// <param name="AddsKeywords">Parses <c>keywordsToAdd</c>.</param>
/// <param name="RemovesKeywords">Parses <c>keywordsToRemove</c>.</param>
/// <param name="Names">Parses <c>fullName</c>.</param>
/// <param name="Fields">The key for each field it sets.</param>
/// <param name="Distribution">How items are added to it.</param>
/// <param name="FormList">Parses <c>formsToAdd</c>.</param>
/// <param name="Excluded">The key excluding records by form, if the type has one.</param>
internal sealed record RobCoType(
    string Folder,
    string Filter,
    string Switch,
    bool AddsKeywords = false,
    bool RemovesKeywords = false,
    bool Names = false,
    IReadOnlyDictionary<RecordField, string>? Fields = null,
    RobCoDistribution Distribution = RobCoDistribution.None,
    bool FormList = false,
    string? Excluded = null)
{
    // keys as object_*.cpp in Zzyxz/RobCo-Patcher 3d1fe66 parse them
    private static readonly Dictionary<string, RobCoType> ByRecordType = new(StringComparer.Ordinal)
    {
        ["Armor"] = new("armor", "filterByArmors", "iEnableArmorPatching", true, true, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.ArmorRating] = "damageResist" }, Excluded: "filterByArmorsExcluded"),
        ["Weapon"] = new("weapon", "filterByWeapons", "iEnableWeaponPatching", true, true, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.Value] = "value", [RecordField.Damage] = "attackDamage" }, Excluded: "filterByWeaponsExcluded"),
        ["Ammunition"] = new("ammo", "filterByAmmos", "iEnableAmmoPatching", true, false, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.Value] = "value", [RecordField.Damage] = "attackDamage" }),
        ["Ingestible"] = new("ingestible", "filterByAlchs", "iEnableIngestiblePatching", true, true, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.Value] = "value" }, Excluded: "filterByAlchsExcluded"),
        ["MiscItem"] = new("misc", "filterByMiscs", "iEnableMiscPatching", true, true, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.Value] = "value" }),
        ["Npc"] = new("npc", "filterByNpcs", "iEnableNPCPatching", true, true, true, Distribution: RobCoDistribution.Npc),
        ["Race"] = new("race", "filterByRaces", "iEnableRacePatching", true, true),
        ["FormList"] = new("formList", "filterByFormLists", "iEnableFormlistPatching", FormList: true),
        ["LeveledItem"] = new("leveledList", "filterByLLs", "iEnableLeveledListPatching", Distribution: RobCoDistribution.LeveledList),
        ["Container"] = new("leveledList", "filterByContainers", "iEnableLeveledListPatching", Distribution: RobCoDistribution.Container),
    };

    public static RobCoType? Of(string recordType) => ByRecordType.GetValueOrDefault(recordType);

    public static IEnumerable<RobCoType> All => ByRecordType.Values;

    private static HashSet<string> Keys(params string[] keys) => new(keys, StringComparer.OrdinalIgnoreCase);

    // filter keys each item patcher parses, per object_*.cpp; any other filter key it never reads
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

    /// <summary>Whether RobCo Patcher's patcher for this type reads the filter key at all.</summary>
    public bool ParsesFilter(string key) => ParsedFilterKeys.TryGetValue(Folder, out var keys) && keys.Contains(key);

    /// <summary>Whether the runtime layer reproduces this type's lines: items whose patchers match by form and keyword.</summary>
    public bool Evaluated => Folder is "armor" or "weapon" or "ammo" or "misc" or "ingestible";
}
