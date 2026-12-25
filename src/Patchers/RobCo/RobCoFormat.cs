// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using PatchStudio.Patchers.RobCo.Folders;

namespace PatchStudio.Patchers.RobCo;

/// <summary>RobCo Patcher's files and keys, as <c>object_*.cpp</c> in Zzyxz/RobCo-Patcher 3d1fe66 parse them.</summary>
internal static class RobCoFormat
{
    public const string Root = "F4SE/Plugins/RobCo_Patcher";
    public const string Settings = "F4SE/Plugins/RobCo_Patcher.ini";

    private static readonly RecordField[] Whole = [RecordField.Value, RecordField.ArmorRating];

    private static readonly Dictionary<string, RuleType> Types = new(StringComparer.Ordinal)
    {
        ["Armor"] = Of<Armor>("Armor") with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys(("weight", RecordField.Weight), ("damageResist", RecordField.ArmorRating)),
            Excluded = "filterByArmorsExcluded",
            BipedSlots = true,
            AttachParentSlots = true,
            Links = new Dictionary<RecordLink, LinkKey> { [RecordLink.InstanceNamingRule] = new("instanceNamingRule") },
            KeywordFilters = true,
            SlotKey = "filterByBipedSlotsOr",
            SlotKeyIsGroup = true,
        },
        ["Weapon"] = Of<Weapon>("Weapon") with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys(("weight", RecordField.Weight), ("value", RecordField.Value), ("attackDamage", RecordField.Damage), ("minRange", RecordField.RangeMin),
                ("maxRange", RecordField.RangeMax), ("attackActionPointCost", RecordField.ActionPointCost), ("bashDamage", RecordField.BashDamage)),
            WholeFields = [.. Whole, RecordField.Damage],
            Excluded = "filterByWeaponsExcluded",
            AttachParentSlots = true,
            Links = new Dictionary<RecordLink, LinkKey> { [RecordLink.Ammo] = new("setNewAmmo", Empties: false), [RecordLink.InstanceNamingRule] = new("instanceNamingRule") },
            KeywordFilters = true,
        },
        ["ConstructibleObject"] = Of<ConstructibleObject>("ConstructibleObject") with
        {
            Links = new Dictionary<RecordLink, LinkKey> { [RecordLink.WorkbenchKeyword] = new("workbenchKeyword") },
        },
        ["WeaponModification"] = ObjectMod("WeaponModification") with { AddsKeywords = true, RemovesKeywords = true, KeywordKeys = RobCoObjectModProperties.KeywordKeys },
        ["ArmorModification"] = ObjectMod("ArmorModification") with { AddsKeywords = true, RemovesKeywords = true, KeywordKeys = RobCoObjectModProperties.KeywordKeys },
        ["NpcModification"] = ObjectMod("NpcModification"),
        ["ObjectModification"] = ObjectMod("ObjectModification"),
        ["Ammunition"] = Of<Ammo>("Ammunition") with
        {
            AddsKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys(("weight", RecordField.Weight), ("value", RecordField.Value), ("attackDamage", RecordField.Damage)),
        },
        ["Ingestible"] = Of<Ingestible>("Ingestible") with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys(("weight", RecordField.Weight), ("value", RecordField.Value)),
            Excluded = "filterByAlchsExcluded",
        },
        ["MiscItem"] = Of<Misc>("MiscItem") with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys(("weight", RecordField.Weight), ("value", RecordField.Value)),
        },
        ["Npc"] = Of<Npc>("Npc") with { AddsKeywords = true, RemovesKeywords = true, Names = true, Distribution = RuleDistribution.Npc },
        ["Race"] = Of<Race>("Race") with { AddsKeywords = true, RemovesKeywords = true },
        ["FormList"] = Of<FormList>("FormList") with { FormList = true },
        ["LeveledItem"] = Of<LeveledList>("LeveledItem") with { Distribution = RuleDistribution.LeveledList },
        ["Container"] = Of<LeveledList>("Container") with { Distribution = RuleDistribution.Container },
    };

    // only a tilde breaks fullName=~...~
    public static readonly RuleFormat Format = new(
        Root, Settings, "//", Types, i => i.Once ? null : ("addToLLs", string.Create(CultureInfo.InvariantCulture, $"{FormRefs.Pipe(i.Item)}~{i.Level}~{i.Count}~{i.ChanceNone}")), n => !n.Contains('~', StringComparison.Ordinal),
        (type, line, modlist) => RobCoRules.ReadFilter(Types[type].Folder, line, modlist));

    // a record type as the folder RobCo Patcher reads it from names and switches it
    private static RuleType Of<TFolder>(string recordType) where TFolder : RobCoFolder => RobCoRules.Folders.OfType<TFolder>().Single().Type(recordType) with { WholeFields = Whole };

    // an NPC's object mods have no keywords property (utility.cpp:136-138)
    private static RuleType ObjectMod(string recordType) => Of<ObjectModification>(recordType) with
    {
        AttachParentSlots = true,
        Properties = RobCoObjectModProperties.Keys,
        Links = new Dictionary<RecordLink, LinkKey> { [RecordLink.AttachPoint] = new("setAttachPoint") },
    };
}
