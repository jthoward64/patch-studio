// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>How an xLODGen layer makes distant terrain; only what differs from what PatchStudio starts with.</summary>
public sealed record TerrainSettings : ILayerSettings
{
    /// <summary>Everything as PatchStudio starts with, for every world.</summary>
    public static TerrainSettings Default { get; } = new();

    /// <summary>The editor IDs of the worlds it makes it for; null for every one that can have it.</summary>
    public IReadOnlyList<string>? Worlds { get; init; }

    /// <summary>xLODGen's options, by the name its settings file has for them.</summary>
    public IReadOnlyDictionary<string, string> Options { get; init; } = new Dictionary<string, string>();

    ToolKind? ILayerSettings.Tool => ToolKind.XLodGen;

    FileBuild ILayerSettings.Built => FileBuild.Together;

    /// <inheritdoc/>
    public bool Equals(TerrainSettings? other) => other is not null && LodSettings.SameOptions(Options, other.Options) && LodSettings.SameWorlds(Worlds, other.Worlds);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Worlds?.Count, Options.Count);
}
