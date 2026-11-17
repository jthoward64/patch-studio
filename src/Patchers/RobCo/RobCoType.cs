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
internal sealed record RobCoType(
    string Folder,
    string Filter,
    string Switch,
    bool AddsKeywords = false,
    bool RemovesKeywords = false,
    bool Names = false,
    IReadOnlyDictionary<RecordField, string>? Fields = null,
    RobCoDistribution Distribution = RobCoDistribution.None,
    bool FormList = false)
{
    // keys as object_*.cpp in Zzyxz/RobCo-Patcher 3d1fe66 parse them
    private static readonly Dictionary<string, RobCoType> ByRecordType = new(StringComparer.Ordinal)
    {
        ["Armor"] = new("armor", "filterByArmors", "iEnableArmorPatching", true, true, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.ArmorRating] = "damageResist" }),
        ["Weapon"] = new("weapon", "filterByWeapons", "iEnableWeaponPatching", true, true, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.Value] = "value", [RecordField.Damage] = "attackDamage" }),
        ["Ammunition"] = new("ammo", "filterByAmmos", "iEnableAmmoPatching", true, false, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.Value] = "value", [RecordField.Damage] = "attackDamage" }),
        ["Ingestible"] = new("ingestible", "filterByAlchs", "iEnableIngestiblePatching", true, true, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.Value] = "value" }),
        ["MiscItem"] = new("misc", "filterByMiscs", "iEnableMiscPatching", true, true, true,
            new Dictionary<RecordField, string> { [RecordField.Weight] = "weight", [RecordField.Value] = "value" }),
        ["Npc"] = new("npc", "filterByNpcs", "iEnableNPCPatching", true, true, true, Distribution: RobCoDistribution.Npc),
        ["Race"] = new("race", "filterByRaces", "iEnableRacePatching", true, true),
        ["FormList"] = new("formList", "filterByFormLists", "iEnableFormlistPatching", FormList: true),
        ["LeveledItem"] = new("leveledList", "filterByLLs", "iEnableLeveledListPatching", Distribution: RobCoDistribution.LeveledList),
        ["Container"] = new("leveledList", "filterByContainers", "iEnableLeveledListPatching", Distribution: RobCoDistribution.Container),
    };

    public static RobCoType? Of(string recordType) => ByRecordType.GetValueOrDefault(recordType);
}
