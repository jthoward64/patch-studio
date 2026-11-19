// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>SkyPatcher's files and keys, as the parse tables in Zzyxz/SkyPatcher 48d1779 define them.</summary>
internal static class SkyPatcherFormat
{
    // runtime only, after a reference's 3D loads; NPC bases cannot be placed this way
    private static readonly RuleType Reference = new("reference", "filterByRefs", "iEnableReferencePatching",
        Links: new Dictionary<RecordLink, LinkKey> { [RecordLink.BaseObject] = new("replaceBaseObject", Empties: false, Accepts: SkyPatcherReferenceBases.Types) },
        FlagSwitches: new Dictionary<RecordFlagKind, string> { [RecordFlagKind.InitiallyDisabled] = "disable" },
        Feature: "iUpdateRefs");

    private static readonly Dictionary<string, RuleType> Types = new(StringComparer.Ordinal)
    {
        ["Armor"] = Scanned(Item("armor", "filterByArmors", "Armor", ("damageResist", RecordField.ArmorRating)) with { BipedSlots = true, SlotKey = "restrictToBipedSlots" }),
        ["Weapon"] = Scanned(Item("weapon", "filterByWeapons", "Weapon", ("attackDamage", RecordField.Damage), ("critDamage", RecordField.CritDamage), ("speed", RecordField.Speed),
            ("reach", RecordField.Reach), ("rangeMin", RecordField.RangeMin), ("rangeMax", RecordField.RangeMax), ("stagger", RecordField.Stagger),
            ("critPercentMult", RecordField.CritChanceMult))),
        ["Ammunition"] = new("ammo", "filterByAmmos", "iEnableAmmoPatching", true, false, true,
            Fields(("weight", RecordField.Weight), ("value", RecordField.Value), ("attackDamage", RecordField.Damage))),
        ["Book"] = Item("book", "filterByBooks", "Book"),
        ["Ingestible"] = Item("ingestible", "filterByAlchs", "Ingestible"),
        ["Ingredient"] = Item("ingredient", "filterByIngs", "Ingredient"),
        ["MiscItem"] = Item("misc", "filterByMiscs", "Misc"),
        ["SoulGem"] = Item("soulGem", "filterBySoulGems", "SoulGem"),
        ["Scroll"] = Item("scroll", "filterByScrolls", "Scroll"),
        ["Location"] = new("location", "filterByLocations", "iEnableLocationPatching", true, true, true,
            Links: new Dictionary<RecordLink, LinkKey> { [RecordLink.ParentLocation] = new("parentLocation") }),
        ["ConstructibleObject"] = new("constructibleObject", "filterByCobjs", "iEnableConstructibleObjectPatching",
            Links: new Dictionary<RecordLink, LinkKey> { [RecordLink.WorkbenchKeyword] = new("workbenchKeyword") }),
        ["PlacedObject"] = Reference,
        ["PlacedNpc"] = Reference,
        ["MagicEffect"] = new("magicEffect", "filterByMgefs", "iEnableMagicEffectPatching", true, true, true),
        ["Spell"] = new("spell", "filterBySpells", "iEnableSpellPatching", true, true, true),
        ["ObjectEffect"] = new("enchantment", "filterByEnchs", "iEnableEnchantmentPatching", true, true, true),
        ["Race"] = new("race", "filterByRaces", "iEnableRacePatching", true, true),
        ["Npc"] = new("npc", "filterByNpcs", "iEnableNPCPatching", true, true, true, Distribution: RuleDistribution.Npc,
            Links: new Dictionary<RecordLink, LinkKey>
            {
                // only skin is known to clear on null (npc.cpp:1125-1140)
                [RecordLink.DefaultOutfit] = new("outfitDefault", Empties: false, Accepts: ["Outfit"]),
                [RecordLink.SleepOutfit] = new("outfitSleep", Empties: false, Accepts: ["Outfit"]),
                [RecordLink.Skin] = new("skin", Accepts: ["Armor"]),
                [RecordLink.Race] = new("race", Empties: false, Accepts: ["Race"]),
                [RecordLink.Class] = new("class", Empties: false, Accepts: ["Class"]),
                [RecordLink.VoiceType] = new("voiceType", Empties: false, Accepts: ["VoiceType"]),
            },
            Entries: new Dictionary<RecordList, EntryKeys>
            {
                [RecordList.Factions] = new(new Dictionary<string, (string, string?)> { ["Faction"] = ("factionsToAdd", "factionsToRemove") }, Ranked: true),
                [RecordList.Perks] = new(new Dictionary<string, (string, string?)> { ["Perk"] = ("perksToAdd", null) }),
                [RecordList.Spells] = new(new Dictionary<string, (string, string?)>
                {
                    ["Spell"] = ("spellsToAdd", "spellsToRemove"),
                    ["LeveledSpell"] = ("levSpellsToAdd", "levSpellsToRemove"),
                    ["Shout"] = ("shoutsToAdd", "shoutsToRemove"),
                }),
            }),
        ["LeveledItem"] = new("leveledList", "filterByLLs", "iEnableLeveledListPatching", Distribution: RuleDistribution.LeveledList),
        ["Container"] = new("container", "filterByContainers", "iEnableContainerPatching", Distribution: RuleDistribution.Container),
        ["Outfit"] = new("outfit", "filterByOutfits", "iEnableOutfitPatching", Distribution: RuleDistribution.FormsToAdd),
        ["FormList"] = new("formList", "filterByFormLists", "iEnableFormListPatching", FormList: true),
        // which cells the folder's form array holds at kDataLoaded is not determinable from source, so only interiors are written
        ["Cell"] = new("cell", "filterByCells", "iEnableCellPatching",
            Fields: Fields(("waterHeight", RecordField.WaterHeight)),
            Flags: SkyPatcherCellFlags.Keys,
            Links: new Dictionary<RecordLink, LinkKey>
            {
                [RecordLink.Location] = new("location"),
                [RecordLink.LightingTemplate] = new("lightingTemplate"),
                [RecordLink.ImageSpace] = new("imageSpace"),
                [RecordLink.Music] = new("musicType"),
                [RecordLink.AcousticSpace] = new("acousticSpace"),
                [RecordLink.EncounterZone] = new("encounterZone"),
                [RecordLink.SkyRegion] = new("skyRegion"),
            }, Reaches: c => c.Trait(Contract.RecordTrait.InteriorCell) == "true"),
    };

    // a name cannot hold the tilde that ends it, the colon that splits clauses, or " ;" that starts a comment
    public static readonly RuleFormat Format = new(
        "SKSE/Plugins/SkyPatcher",
        "SKSE/Plugins/SkyPatcher.ini",
        ";",
        Types,
        i => $"{FormRefs.Pipe(i.Item)}~{i.Level}~{i.Count}",
        n => !n.Contains('~', StringComparison.Ordinal) && !n.Contains(':', StringComparison.Ordinal)
            && !n.Contains(" ;", StringComparison.Ordinal) && !n.Contains("\t;", StringComparison.Ordinal),
        (type, line, modlist) => SkyPatcherRules.ReadFilter(Types[type].Folder, line, modlist));

    // an inventory item with keywords both ways, a name, weight and value
    private static RuleType Item(string folder, string filter, string @switch, params (string Key, RecordField Field)[] extra) =>
        new(folder, filter, $"iEnable{@switch}Patching", true, true, true, Fields([("weight", RecordField.Weight), ("value", RecordField.Value), .. extra]));

    // a scan folder reading the record's keywords as filters
    private static RuleType Scanned(RuleType type) => type with { KeywordFilters = true };

    private static Dictionary<RecordField, string> Fields(params (string Key, RecordField Field)[] fields) => fields.ToDictionary(f => f.Field, f => f.Key);
}
