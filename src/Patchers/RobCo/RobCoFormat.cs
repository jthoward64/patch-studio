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

    // an NPC's object mods have no keywords property (utility.cpp:136-138)
    private static readonly RuleType ObjectModification = new("objectModification", "filterByOMod", "iEnableObjectModificationPatching", AttachParentSlots: true,
        Properties: RobCoObjectModProperties.Keys,
        Links: new Dictionary<RecordLink, LinkKey> { [RecordLink.AttachPoint] = new("setAttachPoint") });

    private static readonly Dictionary<string, RuleType> Types = new(StringComparer.Ordinal)
    {
        ["Armor"] = new("armor", "filterByArmors", "iEnableArmorPatching", true, true, true,
            Fields(("weight", RecordField.Weight), ("damageResist", RecordField.ArmorRating)), Excluded: "filterByArmorsExcluded", BipedSlots: true, AttachParentSlots: true,
            Links: new Dictionary<RecordLink, LinkKey> { [RecordLink.InstanceNamingRule] = new("instanceNamingRule") }, KeywordFilters: true, SlotKey: "filterByBipedSlotsOr", SlotKeyIsGroup: true),
        ["Weapon"] = new("weapon", "filterByWeapons", "iEnableWeaponPatching", true, true, true,
            Fields(("weight", RecordField.Weight), ("value", RecordField.Value), ("attackDamage", RecordField.Damage), ("minRange", RecordField.RangeMin), ("maxRange", RecordField.RangeMax),
                ("attackActionPointCost", RecordField.ActionPointCost), ("bashDamage", RecordField.BashDamage)),
            Excluded: "filterByWeaponsExcluded",
            AttachParentSlots: true,
            Links: new Dictionary<RecordLink, LinkKey> { [RecordLink.Ammo] = new("setNewAmmo", Empties: false), [RecordLink.InstanceNamingRule] = new("instanceNamingRule") },
            KeywordFilters: true),
        ["ConstructibleObject"] = new("constructibleObject", "filterByCobjs", "iEnableConstructibleObjectPatching",
            Links: new Dictionary<RecordLink, LinkKey> { [RecordLink.WorkbenchKeyword] = new("workbenchKeyword") }),
        ["WeaponModification"] = ObjectModification with { AddsKeywords = true, RemovesKeywords = true, KeywordKeys = RobCoObjectModProperties.KeywordKeys },
        ["ArmorModification"] = ObjectModification with { AddsKeywords = true, RemovesKeywords = true, KeywordKeys = RobCoObjectModProperties.KeywordKeys },
        ["NpcModification"] = ObjectModification,
        ["ObjectModification"] = ObjectModification,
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

    // only a tilde breaks fullName=~...~
    public static readonly RuleFormat Format = new(
        Root, Settings, "//", Types, i => $"{FormRefs.Pipe(i.Item)}~{i.Level}~{i.Count}~0", n => !n.Contains('~', StringComparison.Ordinal),
        (type, line, modlist) => RobCoRules.ReadFilter(Types[type].Folder, line, modlist));

    public static IEnumerable<RuleType> All => Types.Values;

    public static RuleType? Of(string recordType) => Types.GetValueOrDefault(recordType);

    private static Dictionary<RecordField, string> Fields(params (string Key, RecordField Field)[] fields) => fields.ToDictionary(f => f.Field, f => f.Key);
}
