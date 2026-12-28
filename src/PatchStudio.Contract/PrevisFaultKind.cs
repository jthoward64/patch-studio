// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>What is wrong with a cell's precombined meshes or previs.</summary>
public enum PrevisFaultKind
{
    /// <summary>The cell comes from a light plugin and has precombined meshes, which the game may not load.</summary>
    LightPlugin,

    /// <summary>The blamed plugin turns previs off for the cell.</summary>
    PrevisTurnedOff,

    /// <summary>The blamed plugin removes the cell's combined references, turning its precombined meshes off.</summary>
    PrecombinesRemoved,

    /// <summary>The blamed plugin removes the cell's precombine date, turning its precombined meshes off.</summary>
    PrecombinesUndated,

    /// <summary>The cell has a precombine date and no combined references, over a version that has them, which the game then takes from it.</summary>
    ReferencesFromBelow,

    /// <summary>The blamed plugin's combined reference or landscape is undated or newer than the precombines, so the game turns them off.</summary>
    TurnedOffByGame,

    /// <summary>The precombined meshes show a combined reference as it was before the blamed plugin changed it.</summary>
    Outdated,

    /// <summary>A combined reference is deleted or disabled, yet still drawn in the precombined meshes.</summary>
    StillDrawn,

    /// <summary>A reference the cell's previs shows and hides is deleted, so what previs hides behind it stays hidden.</summary>
    DeletedInPrevis,

    /// <summary>A combined reference is moved, yet still drawn where it was, so it shows twice or the move is lost.</summary>
    Moved,

    /// <summary>A combined reference is not one the game combines: its base object is no static or static collection, or an override gives it an enable parent,
    /// attach reference, emittance, location reference type, script or link.</summary>
    NotCombinable,

    /// <summary>A combined reference's base object has a different model since the precombines were made.</summary>
    ModelChanged,

    /// <summary>A precombined mesh the cell names is missing.</summary>
    MeshMissing,

    /// <summary>A precombined mesh comes from the archive of a plugin that does not override the cell.</summary>
    MeshFromElsewhere,

    /// <summary>The cell's precombined meshes come from several plugins.</summary>
    MeshesMixed,

    /// <summary>The plugin whose archive holds the cell's precombined meshes overrides the cell as a partial form.</summary>
    PartialMeshOwner,

    /// <summary>The cell pairs a precombined mesh with other references than the plugin of the mod installing it does.</summary>
    ReferencesDiffer,

    /// <summary>The previs file of the cell's cluster is missing.</summary>
    PrevisMissing,

    /// <summary>The cell's precombines, from the blamed plugin, are newer than its cluster's previs.</summary>
    PrevisOlder,

    /// <summary>The cluster's previs was built without the blamed plugin, whose precombines the cell uses.</summary>
    PrevisForOther,

    /// <summary>The blamed plugin changes the cell's landscape since its cluster's previs was built.</summary>
    LandAfterPrevis,

    /// <summary>The blamed plugin's previs lists no references over a version that does, which the game then takes from it.</summary>
    PrevisFromBelow,

    /// <summary>The cell's precombines were built without the blamed plugin, which adds many references to it that the game could combine.</summary>
    Uncombined,
}
