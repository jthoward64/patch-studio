// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>SPID-F4, Fallout 4's build.</summary>
internal sealed class Fallout4Spid : SpidGame
{
    public static Fallout4Spid Instance { get; } = new();

    private Fallout4Spid()
    {
    }

    public override RuntimeStage Stage { get; } = new(ExtenderMessage.F4seActorLoad, "po3_SpellPerkItemDistributorF4.dll");

    public override FormKey Player { get; } = new(ModKey.FromFileName("Fallout4.esm"), 0x000007);

    // no Final modifier: FinalOutfit names no type (LookupConfigs.h:300-310)
    public override string Unmodified(string key) => key;

    public override bool ActorStateTraits => false;

    // the chance is read with stod, which stops at a trailing ! but fails on one alone (LookupConfigs.h:505-515)
    public override bool DeterministicChance => false;

    // AV(min max): an actor value info by form or editor ID, its first word once the piece's other characters are spaces (LookupConfigs.h:397-412)
    public override bool? ValueFilter(string piece)
    {
        var tokens = SpidText.Alphanumeric(piece).Split(' ');
        return tokens.Length >= 2 && tokens.Skip(1).Take(2).All(t => CNumbers.Stof(t).Value is not null) ? true : null;
    }

    public override string ValueFiltersProblem => Strings.ActorValueFilters;

    // TESBoundObjects an NPC can carry (LookupForms.cpp:47)
    public override IReadOnlyList<string> Items { get; } =
        ["Armor", "Weapon", "Ammunition", "MiscItem", "Book", "Ingestible", "Holotape", "Key", "Light", "LeveledItem"];

    // a placed actor is not on the filter whitelist, so is dropped as a filter (Cache.h:5-18)
    public override IReadOnlyList<string> Unmatched { get; } =
        ["Weapon", "Ammunition", "MiscItem", "Book", "Ingestible", "Holotape", "LeveledItem", "LeveledNpc", "Package", "PlacedNpc"];

    // outfits with the rest, before items (Distribute.cpp:13-146)
    public override IReadOnlyList<SpidType> Order { get; } =
    [
        SpidType.Keyword, SpidType.Faction, SpidType.Perk, SpidType.Spell, SpidType.LevSpell, SpidType.Package, SpidType.Outfit,
        SpidType.SleepOutfit, SpidType.Item, SpidType.Skin,
    ];

    // any NPC whose default outfit differs, which then carries SPID_ProcessedOutfit (Distribute.cpp:100-109)
    public override bool OutfitNeedsDefault => false;

    // TESNPC keeps no editor ID, so an NPC's and its template's read empty (LookupNPC.cpp:6-9)
    public override bool NpcEditorIds(IModlistContext modlist) => false;
}
