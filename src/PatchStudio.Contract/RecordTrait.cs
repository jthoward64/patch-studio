// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A fact only a game's own record shape holds, which <see cref="IRecordContext.Trait"/> reads.</summary>
public enum RecordTrait
{
    /// <summary>An armor's type: <c>LightArmor</c>, <c>HeavyArmor</c> or <c>Clothing</c>.</summary>
    ArmorType,

    /// <summary>Whether an armor or weapon carries an enchantment: <c>true</c> or <c>false</c>.</summary>
    Enchanted,

    /// <summary>Whether an armor or weapon is built from a template: <c>true</c> or <c>false</c>.</summary>
    Templated,

    /// <summary>A weapon's animation type as the game names it, such as <c>OneHandSword</c>.</summary>
    WeaponAnimation,

    /// <summary>Whether ammunition is a bolt: <c>true</c> or <c>false</c>.</summary>
    Bolt,

    /// <summary>Whether a cell is an interior: <c>true</c> or <c>false</c>.</summary>
    InteriorCell,

    /// <summary>Whether an NPC is female: <c>true</c> or <c>false</c>.</summary>
    Female,

    /// <summary>Whether an NPC is unique: <c>true</c> or <c>false</c>.</summary>
    Unique,

    /// <summary>Whether an NPC is summonable: <c>true</c> or <c>false</c>.</summary>
    Summonable,

    /// <summary>Whether an NPC's level follows the player's: <c>true</c> or <c>false</c>.</summary>
    PcLevelMult,

    /// <summary>Whether a race is a child race: <c>true</c> or <c>false</c>.</summary>
    Child,

    /// <summary>The model path the game's TESModel part of the record holds, as the plugin writes it; Skyrim records only so far.</summary>
    Model,

    /// <summary>Whether an ingestible is a poison: <c>true</c> or <c>false</c>.</summary>
    Poison,

    /// <summary>Whether an ingestible (food and not a poison) or an ingredient is food: <c>true</c> or <c>false</c>.</summary>
    Food,

    /// <summary>What a book teaches: <c>Spell</c>, <c>Skill</c> or <c>Nothing</c>.</summary>
    BookTeaches,

    /// <summary>The largest soul a soul gem holds, by the game's soul level number, <c>0</c> to <c>5</c>.</summary>
    SoulCapacity,

    /// <summary>The soul a soul gem holds, by the game's soul level number, <c>0</c> to <c>5</c>.</summary>
    ContainedSoul,

    /// <summary>Whether a soul gem can hold an NPC's soul: <c>true</c> or <c>false</c>.</summary>
    HoldsNpcSoul,

    /// <summary>A spell's, scroll's, enchantment's or magic effect's casting type, by the game's number.</summary>
    CastType,

    /// <summary>A spell's, scroll's, enchantment's or magic effect's delivery, by the game's number.</summary>
    Delivery,

    /// <summary>A spell's, scroll's or enchantment's spell type, by the game's number.</summary>
    SpellType,

    /// <summary>Whether a magic effect is hostile: <c>true</c> or <c>false</c>.</summary>
    Hostile,

    /// <summary>Whether a magic effect is dispelled by keywords: <c>true</c> or <c>false</c>.</summary>
    DispelWithKeywords,

    /// <summary>The actor value resisting a magic effect, by the game's number, <c>-1</c> for none.</summary>
    ResistValue,

    /// <summary>A race's male skeleton model path, as the plugin writes it.</summary>
    MaleSkeletonModel,

    /// <summary>A race's female skeleton model path, as the plugin writes it.</summary>
    FemaleSkeletonModel,

    /// <summary>The description the game shows for the record, such as an armor's, book's or perk's; changed by <see cref="Edits.SetDescription"/>.</summary>
    Description,
}
