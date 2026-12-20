// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>How a project is opened, fixed for as long as it stays open.</summary>
/// <param name="MeshShape">Whether patchers may measure what armor covers from its meshes.</param>
/// <param name="QuietPatchers">IDs of the patchers whose Recipes suggest nothing; still replayed where the project applied them.</param>
/// <param name="OffersMissing">Whether patchers offer Traits for mods the load order lacks, where they can.</param>
/// <param name="Caches">The folder what is built from a modlist is kept in between sessions, a folder per modlist; null keeps nothing.</param>
/// <param name="MeshSiblings">What the host's Copy From Mesh Siblings Recipe is called and says; null to offer it not.</param>
/// <param name="Modlist">The ID of the modlist the project is bound to, whose caches the session keeps; empty for none.</param>
/// <param name="UndoLimit">The most steps kept for undo; the oldest is dropped past it.</param>
public sealed record SessionOptions(
    bool MeshShape, IReadOnlySet<string> QuietPatchers, bool OffersMissing = false, string? Caches = null, MeshSiblingsWords? MeshSiblings = null, Guid Modlist = default,
    int UndoLimit = ProjectHistory.DefaultLimit)
{
    /// <summary>Mesh shape not measured, every patcher suggesting and no missing mods' Traits, as the settings start out.</summary>
    public static SessionOptions Default { get; } = new(false, new HashSet<string>());

    /// <summary>What the host knows of the program that made a layer: the version it would run at now, such as a Synthesis patcher's from its source as
    /// last fetched, and its earlier outputs; null, or a null answer, leaves each run at its own version with nothing superseded.</summary>
    public Func<Projects.LayerRun, ILayerTool?>? Tools { get; init; }

    /// <summary>The host's words for a record field, by Mutagen's name for it, which patchers are given; null leaves the name.</summary>
    public Func<string, string>? FieldNames { get; init; }

    /// <summary>What programs run outside PatchStudio last ran with, as the host reads their outputs in the modlist; null reads none.</summary>
    public Func<GameData, IReadOnlyList<OutsideRun>>? OutsideRuns { get; init; }

    /// <summary>BodySlide's outfits as built into the modlist outside any project, as the host reads them; null reads none.</summary>
    public Func<GameData, BodySlideBuilds>? BodySlideBuilds { get; init; }

    /// <summary>A DynDOLOD layer's settings as its run takes them, the preset installed filled in under the layer's own; null, or a null answer, when that
    /// cannot be told.</summary>
    public Func<Contract.Projects.LodSettings, Contract.Projects.LodSettings?>? LodAsRun { get; init; }
}
