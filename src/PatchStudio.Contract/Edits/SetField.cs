// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>A numeric field an Edit can set.</summary>
public enum RecordField
{
    /// <summary>Carry weight.</summary>
    Weight,

    /// <summary>Gold or cap value.</summary>
    Value,

    /// <summary>An armor's rating.</summary>
    ArmorRating,

    /// <summary>A weapon's base damage.</summary>
    Damage,

    /// <summary>A weapon's attack speed multiplier.</summary>
    Speed,

    /// <summary>A weapon's reach multiplier.</summary>
    Reach,

    /// <summary>A weapon's critical hit damage.</summary>
    CritDamage,

    /// <summary>A weapon's stagger.</summary>
    Stagger,

    /// <summary>A ranged weapon's minimum range.</summary>
    RangeMin,

    /// <summary>A ranged weapon's maximum range.</summary>
    RangeMax,

    /// <summary>A Fallout 4 weapon's action point cost.</summary>
    ActionPointCost,

    /// <summary>A Skyrim weapon's critical hit chance multiplier.</summary>
    CritChanceMult,

    /// <summary>A Fallout 4 weapon's critical hit damage multiplier.</summary>
    CritDamageMult,

    /// <summary>A Fallout 4 weapon's bash damage.</summary>
    BashDamage,

    /// <summary>An interior cell's water height, or an exterior one's own in place of its worldspace's.</summary>
    WaterHeight,

    /// <summary>A global variable's value; a whole number for a short or long one.</summary>
    GlobalValue,

    /// <summary>An NPC's level; none for one whose level follows the player's, which setting it replaces with this fixed level.</summary>
    Level,

    /// <summary>A placed reference's position along the X axis.</summary>
    PositionX,

    /// <summary>A placed reference's position along the Y axis.</summary>
    PositionY,

    /// <summary>A placed reference's position along the Z axis.</summary>
    PositionZ,

    /// <summary>A placed reference's rotation about the X axis, in radians.</summary>
    RotationX,

    /// <summary>A placed reference's rotation about the Y axis, in radians.</summary>
    RotationY,

    /// <summary>A placed reference's rotation about the Z axis, in radians.</summary>
    RotationZ,

    /// <summary>A placed reference's scale; 1 is its base's own size.</summary>
    Scale,

    /// <summary>An NPC's height, as a multiple of its race's.</summary>
    Height,

    /// <summary>A spell's, scroll's or enchantment's cost, which the game uses in place of the one its effects give when its cost override flag is on.</summary>
    BaseCost,

    /// <summary>A spell's, scroll's or enchantment's charge time, in seconds.</summary>
    ChargeTime,

    /// <summary>An enchantment's charge amount.</summary>
    EnchantmentAmount,

    /// <summary>The chance in percent that a leveled list gives nothing.</summary>
    ChanceNone,

    /// <summary>A Fallout 4 leveled list's max count.</summary>
    MaxCount,
    /// <summary>The lowest level an NPC whose level follows the player's takes.</summary>
    CalcLevelMin,

    /// <summary>The highest level an NPC whose level follows the player's takes.</summary>
    CalcLevelMax,

    /// <summary>
    /// The multiple of the player's level an NPC takes; none for one with a fixed level, which setting it makes follow the player's.
    /// </summary>
    LevelMult,

    /// <summary>What a Fallout 4 NPC's experience reward is offset by.</summary>
    XpValueOffset,

    /// <summary>A projectile's speed.</summary>
    ProjectileSpeed,

    /// <summary>How far a projectile flies.</summary>
    ProjectileRange,

    /// <summary>How strongly a projectile falls.</summary>
    Gravity,

    /// <summary>A race's base mass.</summary>
    Mass,

    /// <summary>A race's base carry weight.</summary>
    CarryWeight,

    /// <summary>A race's starting health.</summary>
    StartingHealth,

    /// <summary>A race's starting stamina.</summary>
    StartingStamina,

    /// <summary>A race's starting magicka.</summary>
    StartingMagicka,

    /// <summary>A race's health regeneration rate.</summary>
    HealthRegen,

    /// <summary>A race's stamina regeneration rate.</summary>
    StaminaRegen,

    /// <summary>A race's magicka regeneration rate.</summary>
    MagickaRegen,

    /// <summary>A race's unarmed damage.</summary>
    UnarmedDamage,

    /// <summary>A race's unarmed reach.</summary>
    UnarmedReach,

    /// <summary>A race's height for men.</summary>
    MaleHeight,

    /// <summary>A race's height for women.</summary>
    FemaleHeight,

    /// <summary>A race's build for men.</summary>
    MaleWeight,

    /// <summary>A race's build for women.</summary>
    FemaleWeight,

    /// <summary>How fast a race speeds up.</summary>
    AccelerationRate,

    /// <summary>How fast a race slows down.</summary>
    DecelerationRate,

    /// <summary>How fast a race turns.</summary>
    AngularAccelerationRate,

    /// <summary>How far off a race's aim may be.</summary>
    AimAngleTolerance,

    /// <summary>How many of its created object a recipe makes.</summary>
    CreatedObjectCount,

    /// <summary>How far a heels framework raises whoever wears an armor, in game units; files the framework reads keep it, not the plugin, so it reads 0
    /// until a framework or Edit gives it.</summary>
    HeelHeight,
}

/// <summary>Sets a numeric field.</summary>
/// <param name="Field">Which field.</param>
/// <param name="Value">The new value.</param>
public sealed record SetField(RecordField Field, double Value) : Change;

/// <summary>Adds to a numeric field the record has.</summary>
/// <param name="Field">Which field.</param>
/// <param name="Amount">What is added; negative to take away.</param>
/// <param name="Whole">How the sum is kept as a whole number; null to keep it as computed.</param>
public sealed record AddToField(RecordField Field, double Amount, WholeResult? Whole = null) : Change;

/// <summary>Multiplies a numeric field the record has.</summary>
/// <param name="Field">Which field.</param>
/// <param name="Factor">What it is multiplied by.</param>
/// <param name="Whole">How the product is kept as a whole number; null to keep it as computed.</param>
public sealed record MultiplyField(RecordField Field, double Factor, WholeResult? Whole = null) : Change;
