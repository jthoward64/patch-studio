// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Skyrim's SPID.</summary>
internal sealed class SkyrimSpid : SpidGame
{
    public static SkyrimSpid Instance { get; } = new();

    private SkyrimSpid()
    {
    }

    public override RuntimeStage Stage { get; } = new(ExtenderMessage.SkseActorLoad, "po3_SpellPerkItemDistributor.dll");

    public override FormKey Player { get; } = new(ModKey.FromFileName("Skyrim.esm"), 0x000007);

    // Final marks an outfit that later ones do not replace (LookupConfigs.h:338-357)
    public override string Unmodified(string key) => key.StartsWith("Final", StringComparison.Ordinal) ? key[5..] : key;

    public override bool ActorStateTraits => true;

    public override bool DeterministicChance => true;

    // skill(min/max), or wskill(min/max) for a class's skill weight; a skill index of 18 or more is ignored (LookupConfigs.h:436-485)
    public override bool? ValueFilter(string piece)
    {
        var cleaned = SpidText.Alphanumeric(piece);
        var tokens = (piece[0] == 'w' ? cleaned[1..] : cleaned).Split(' ');
        if (CNumbers.Stoul(tokens[0]).Value is not { } skill)
        {
            return null;
        }
        if (skill >= 18)
        {
            return false;
        }
        return tokens.Length >= 2 && tokens.Skip(1).Take(2).All(t => CNumbers.Stoul(t).Value is not null) ? true : null;
    }

    public override string ValueFiltersProblem => Strings.SkillFilters;

    public override IReadOnlyList<string> Items { get; } =
        ["Armor", "Weapon", "Ammunition", "MiscItem", "Book", "Ingestible", "Ingredient", "Scroll", "SoulGem", "Key", "Light", "LeveledItem"];

    public override IReadOnlyList<string> Unmatched { get; } =
        ["Weapon", "Ammunition", "MiscItem", "Book", "Ingestible", "Ingredient", "LeveledItem", "LeveledNpc", "Shout", "Package"];

    // outfits after the rest (Distribute.cpp:10-132, DistributeManager.cpp)
    public override IReadOnlyList<SpidType> Order { get; } =
    [
        SpidType.Keyword, SpidType.Faction, SpidType.Perk, SpidType.Spell, SpidType.LevSpell, SpidType.Shout, SpidType.Package, SpidType.Item,
        SpidType.Skin, SpidType.SleepOutfit, SpidType.Outfit,
    ];

    // the outfit manager replaces only a default outfit (OutfitManager.cpp:106-150)
    public override bool OutfitNeedsDefault => true;

    public override bool NpcEditorIds(IModlistContext modlist) => modlist.FileExists(Po3Tweaks.Path);
}
