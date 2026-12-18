// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>A flag an Edit can turn on or off.</summary>
public enum RecordFlagKind
{
    /// <summary>A cell has water.</summary>
    HasWater,

    /// <summary>A cell cannot be fast travelled from.</summary>
    CantTravelFromHere,

    /// <summary>A cell shows no distant water.</summary>
    NoLodWater,

    /// <summary>Taking things or sneaking in a cell is not a crime.</summary>
    PublicArea,

    /// <summary>A cell was hand changed in the editor.</summary>
    HandChanged,

    /// <summary>An interior cell shows the sky.</summary>
    ShowSky,

    /// <summary>An interior cell is lit by the sky.</summary>
    UseSkyLighting,

    /// <summary>A Fallout 4 interior cell is left out of the editor's interior list.</summary>
    HiddenFromInteriorCellList,

    /// <summary>A Fallout 4 cell casts sunlight shadows.</summary>
    SunlightShadows,

    /// <summary>A Fallout 4 cell shows only its distant LOD.</summary>
    DistantLodOnly,

    /// <summary>Followers cannot travel into a Fallout 4 cell.</summary>
    PlayerFollowersCannotTravelHere,

    /// <summary>A placed reference starts disabled.</summary>
    InitiallyDisabled,

    /// <summary>A leveled list picks from every entry up to the player's level, not only the highest.</summary>
    CalculateFromAllLevels,

    /// <summary>A leveled list picks again for each item of an entry's count.</summary>
    CalculateForEachItem,

    /// <summary>A leveled list gives every entry it can.</summary>
    UseAll,

    /// <summary>A Skyrim leveled list is special loot.</summary>
    SpecialLoot,
    /// <summary>An NPC's stats are worked out from its level and class.</summary>
    AutoCalcStats,

    /// <summary>
    /// An NPC's level follows the player's. The game keeps one number for both, so turning it on reads a fixed level as thousandths of
    /// the player's, and turning it off the reverse.
    /// </summary>
    PcLevelMult,

    /// <summary>An NPC cannot die, only be knocked down.</summary>
    Essential,

    /// <summary>An NPC can be killed only by the player.</summary>
    Protected,

    /// <summary>An NPC is a face preset in character creation.</summary>
    IsCharGenFacePreset,

    /// <summary>An NPC comes back after it dies.</summary>
    Respawn,

    /// <summary>An NPC is one of a kind.</summary>
    Unique,

    /// <summary>An NPC does not count toward the stealth meter.</summary>
    DoesntAffectStealthMeter,

    /// <summary>An NPC takes data from its template.</summary>
    UseTemplate,

    /// <summary>An NPC can be summoned.</summary>
    Summonable,

    /// <summary>An NPC leaves no blood.</summary>
    DoesNotBleed,

    /// <summary>An NPC uses its own bleedout threshold.</summary>
    BleedoutOverride,

    /// <summary>An NPC uses the other sex's animations.</summary>
    OppositeGenderAnims,

    /// <summary>An NPC is female.</summary>
    Female,

    /// <summary>An NPC takes its race, face and body from its template.</summary>
    TemplateTraits,

    /// <summary>An NPC is a simple actor.</summary>
    SimpleActor,

    /// <summary>An NPC loops its script.</summary>
    LoopedScript,

    /// <summary>An NPC loops its audio.</summary>
    LoopedAudio,

    /// <summary>An NPC is a ghost.</summary>
    IsGhost,

    /// <summary>An NPC cannot be harmed.</summary>
    Invulnerable,

    /// <summary>A magic effect is hostile.</summary>
    Hostile,

    /// <summary>A magic effect's change wears off when it ends.</summary>
    Recover,

    /// <summary>A magic effect harms its target.</summary>
    Detrimental,

    /// <summary>A magic effect's placed object snaps to the navmesh.</summary>
    SnapToNavmesh,

    /// <summary>A magic effect sends no hit event.</summary>
    NoHitEvent,

    /// <summary>A magic effect dispels effects with its keywords.</summary>
    DispelWithKeywords,

    /// <summary>A magic effect has no duration.</summary>
    NoDuration,

    /// <summary>A magic effect has no magnitude.</summary>
    NoMagnitude,

    /// <summary>A magic effect has no area.</summary>
    NoArea,

    /// <summary>A magic effect's visuals stay while it lasts.</summary>
    FXPersist,

    /// <summary>A magic effect shows gore.</summary>
    GoryVisuals,

    /// <summary>A magic effect is hidden in menus.</summary>
    HideInUI,

    /// <summary>A magic effect cannot be cast again while it lasts.</summary>
    NoRecast,

    /// <summary>A magic effect's magnitude scales with power.</summary>
    PowerAffectsMagnitude,

    /// <summary>A magic effect's duration scales with power.</summary>
    PowerAffectsDuration,

    /// <summary>A magic effect causes no pain reaction.</summary>
    Painless,

    /// <summary>A magic effect shows no hit effect.</summary>
    NoHitEffect,

    /// <summary>A magic effect stays after death.</summary>
    NoDeathDispel,
}

/// <summary>Turns a flag on or off.</summary>
/// <param name="Flag">Which flag.</param>
/// <param name="On">Whether it is on.</param>
public sealed record SetRecordFlag(RecordFlagKind Flag, bool On) : Change;
