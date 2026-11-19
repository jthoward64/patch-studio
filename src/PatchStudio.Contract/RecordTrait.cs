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
}
