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
}

/// <summary>Turns a flag on or off.</summary>
/// <param name="Flag">Which flag.</param>
/// <param name="On">Whether it is on.</param>
public sealed record SetRecordFlag(RecordFlagKind Flag, bool On) : Change;
