// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using PatchStudio.Patchers.SkyPatcher.Folders;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>SkyPatcher's files and keys, as the parse tables in Zzyxz/SkyPatcher 48d1779 define them.</summary>
internal static class SkyPatcherFormat
{
    public const string Root = "SKSE/Plugins/SkyPatcher";
    public const string Settings = "SKSE/Plugins/SkyPatcher.ini";

    private static readonly RecordField[] Whole =
        [RecordField.Value, RecordField.ArmorRating, RecordField.CritDamage, RecordField.BaseCost, RecordField.EnchantmentAmount, RecordField.ChanceNone];

    private static readonly Dictionary<string, RuleType> Types = new(StringComparer.Ordinal)
    {
        ["Armor"] = Scanned(Item<Armor>("Armor", ("damageResist", RecordField.ArmorRating)) with { BipedSlots = true, SlotKey = "restrictToBipedSlots" }),
        ["Weapon"] = Scanned(Item<Weapon>(
            "Weapon", ("attackDamage", RecordField.Damage), ("critDamage", RecordField.CritDamage), ("speed", RecordField.Speed),
            ("reach", RecordField.Reach), ("rangeMin", RecordField.RangeMin), ("rangeMax", RecordField.RangeMax), ("stagger", RecordField.Stagger),
            ("critPercentMult", RecordField.CritChanceMult)) with
        {
            WholeFields = [.. Whole, RecordField.Damage],
        }),
        ["Ammunition"] = Of<Ammo>("Ammunition") with
        {
            AddsKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys(("weight", RecordField.Weight), ("value", RecordField.Value), ("attackDamage", RecordField.Damage)),
        },
        ["Book"] = Item<Book>("Book"),
        ["Ingestible"] = Item<Ingestible>("Ingestible"),
        ["Ingredient"] = Item<Ingredient>("Ingredient"),
        ["MiscItem"] = Item<Misc>("MiscItem"),
        ["SoulGem"] = Item<SoulGem>("SoulGem"),
        ["Scroll"] = Item<Scroll>("Scroll", ("baseCost", RecordField.BaseCost), ("chargeTime", RecordField.ChargeTime)),
        ["Location"] = Of<Location>("Location") with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Links = new Dictionary<RecordLink, LinkKey> { [RecordLink.ParentLocation] = new("parentLocation") },
        },
        ["ConstructibleObject"] = Of<ConstructibleObject>("ConstructibleObject") with
        {
            Links = new Dictionary<RecordLink, LinkKey> { [RecordLink.WorkbenchKeyword] = new("workbenchKeyword") },
        },
        ["PlacedObject"] = Reference("PlacedObject"),
        ["PlacedNpc"] = Reference("PlacedNpc"),
        ["MagicEffect"] = Of<MagicEffect>("MagicEffect") with { AddsKeywords = true, RemovesKeywords = true, Names = true },
        ["Spell"] = Of<Spell>("Spell") with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys(("baseCost", RecordField.BaseCost), ("chargeTime", RecordField.ChargeTime)),
        },
        ["ObjectEffect"] = Of<Enchantment>("ObjectEffect") with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys(("baseCost", RecordField.BaseCost), ("enchantmentAmount", RecordField.EnchantmentAmount), ("chargeTime", RecordField.ChargeTime)),
        },
        ["Race"] = Of<Race>("Race") with { AddsKeywords = true, RemovesKeywords = true },
        ["Npc"] = Of<Npc>("Npc") with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Distribution = RuleDistribution.Npc,
            Fields = RuleType.FieldKeys(("weight", RecordField.Weight), ("height", RecordField.Height)),
            Links = new Dictionary<RecordLink, LinkKey>
            {
                // only skin and the death item are known to clear on null (npc.cpp:1112-1140)
                [RecordLink.DefaultOutfit] = new("outfitDefault", Empties: false, Accepts: ["Outfit"]),
                [RecordLink.SleepOutfit] = new("outfitSleep", Empties: false, Accepts: ["Outfit"]),
                [RecordLink.Skin] = new("skin", Accepts: ["Armor"]),
                [RecordLink.DeathItem] = new("deathItem", Accepts: ["LeveledItem"]),
                [RecordLink.Race] = new("race", Empties: false, Accepts: ["Race"]),
                [RecordLink.Class] = new("class", Empties: false, Accepts: ["Class"]),
                [RecordLink.VoiceType] = new("voiceType", Empties: false, Accepts: ["VoiceType"]),
            },
            Entries = new Dictionary<RecordList, EntryKeys>
            {
                [RecordList.Factions] = new(new Dictionary<string, (string, string?)> { ["Faction"] = ("factionsToAdd", "factionsToRemove") }, Ranked: true),
                [RecordList.Perks] = new(new Dictionary<string, (string, string?)> { ["Perk"] = ("perksToAdd", null) }, Rank: 1),
                [RecordList.Spells] = new(new Dictionary<string, (string, string?)>
                {
                    ["Spell"] = ("spellsToAdd", "spellsToRemove"),
                    ["LeveledSpell"] = ("levSpellsToAdd", "levSpellsToRemove"),
                    ["Shout"] = ("shoutsToAdd", "shoutsToRemove"),
                }),
            },
        },
        ["LeveledItem"] = LeveledList("LeveledItem"),
        ["LeveledNpc"] = LeveledList("LeveledNpc"),
        ["Container"] = Of<Container>("Container") with { Distribution = RuleDistribution.Container },
        ["Outfit"] = Of<Outfit>("Outfit") with { Distribution = RuleDistribution.FormsToAdd },
        ["FormList"] = Of<FormList>("FormList") with { FormList = true },
        // which cells the folder's form array holds at kDataLoaded is not determinable from source, so only interiors are written
        ["Cell"] = Of<Cell>("Cell") with
        {
            Fields = RuleType.FieldKeys(("waterHeight", RecordField.WaterHeight)),
            Flags = SkyPatcherCellFlags.Keys,
            Links = new Dictionary<RecordLink, LinkKey>
            {
                [RecordLink.Location] = new("location"),
                [RecordLink.LightingTemplate] = new("lightingTemplate"),
                [RecordLink.ImageSpace] = new("imageSpace"),
                [RecordLink.Music] = new("musicType"),
                [RecordLink.AcousticSpace] = new("acousticSpace"),
                [RecordLink.EncounterZone] = new("encounterZone"),
                [RecordLink.SkyRegion] = new("skyRegion"),
            },
            Reaches = c => c.Trait(Contract.RecordTrait.InteriorCell) == "true",
        },
    };

    // a name cannot hold the tilde that ends it, the colon that splits clauses, or " ;" that starts a comment
    public static readonly RuleFormat Format = new(
        Root,
        Settings,
        ";",
        Types,
        // a per-entry chance of none is Fallout 4's
        i => i.ChanceNone != 0 ? null : (i.Once ? "addOnceToLLs" : "addToLLs", string.Create(CultureInfo.InvariantCulture, $"{FormRefs.Pipe(i.Item)}~{i.Level}~{i.Count}")),
        n => !n.Contains('~', StringComparison.Ordinal) && !n.Contains(':', StringComparison.Ordinal)
            && !n.Contains(" ;", StringComparison.Ordinal) && !n.Contains("\t;", StringComparison.Ordinal),
        (type, line, modlist) => SkyPatcherRules.ReadFilter(Types[type].Folder, line, modlist));

    private static RuleType LeveledList(string recordType) => Of<LeveledList>(recordType) with
    {
        Distribution = RuleDistribution.LeveledList,
        Fields = RuleType.FieldKeys(("chanceNone", RecordField.ChanceNone)),
        Links = new Dictionary<RecordLink, LinkKey> { [RecordLink.ChanceGlobal] = new("chanceGlobal", Accepts: Folders.LeveledList.Globals) },
    };

    // a record type as the folder SkyPatcher reads it from names and switches it
    private static RuleType Of<TFolder>(string recordType) where TFolder : SkyPatcherFolder => SkyPatcherRules.Folders.OfType<TFolder>().Single().Type(recordType) with { WholeFields = Whole };

    // an inventory item with keywords both ways, a name, weight and value
    private static RuleType Item<TFolder>(string recordType, params (string Key, RecordField Field)[] extra) where TFolder : SkyPatcherFolder =>
        Of<TFolder>(recordType) with
        {
            AddsKeywords = true,
            RemovesKeywords = true,
            Names = true,
            Fields = RuleType.FieldKeys([("weight", RecordField.Weight), ("value", RecordField.Value), .. extra]),
        };

    // runtime only, after a reference's 3D loads; NPC bases cannot be placed this way
    private static RuleType Reference(string recordType) => Of<Folders.Reference>(recordType) with
    {
        Links = new Dictionary<RecordLink, LinkKey> { [RecordLink.BaseObject] = new("replaceBaseObject", Empties: false, Accepts: SkyPatcherReferenceBases.Types) },
        FlagSwitches = new Dictionary<RecordFlagKind, string> { [RecordFlagKind.InitiallyDisabled] = "disable" },
    };

    // a scan folder reading the record's keywords as filters
    private static RuleType Scanned(RuleType type) => type with { KeywordFilters = true };
}
