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
}

/// <summary>Turns a flag on or off.</summary>
/// <param name="Flag">Which flag.</param>
/// <param name="On">Whether it is on.</param>
public sealed record SetRecordFlag(RecordFlagKind Flag, bool On) : Change;
