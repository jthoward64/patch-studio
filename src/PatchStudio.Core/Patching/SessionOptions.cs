// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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

    /// <summary>Where files of layers are kept while the project has no folder; <see cref="Projects.LayerFolder.DefaultRoot"/> when null.</summary>
    public string? Layers { get; init; }

    /// <summary>The version the tool that made a layer would run at now, such as a Synthesis patcher's from its source as last fetched; null leaves each at the version it ran at.</summary>
    public Func<Projects.LayerRun, string?>? ToolVersion { get; init; }
}
