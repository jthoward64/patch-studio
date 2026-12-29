// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>How a lodlite layer makes distant terrain, objects and trees.</summary>
public sealed record LodliteSettings : ILayerSettings
{
    /// <summary>As lodlite starts, for every world.</summary>
    public static LodliteSettings Default { get; } = new();

    /// <summary>The pixels there can be along a tree's largest side.</summary>
    public static IReadOnlyList<int> TreeSizes { get; } = [256, 384, 512, 768];

    /// <summary>The editor IDs of the worlds it makes it for; null for every one that can have it.</summary>
    public IReadOnlyList<string>? Worlds { get; init; }

    public bool Terrain { get; init; } = true;

    /// <summary>Whether the land's own colours are in the textures of terrain.</summary>
    public bool VertexColors { get; init; } = true;

    public bool Trees { get; init; } = true;

    /// <summary>One of <see cref="TreeSizes"/>.</summary>
    public int TreeSize { get; init; } = 384;

    /// <summary>Whether objects without a model for far away get one made from their own.</summary>
    public bool Generated { get; init; } = true;

    /// <summary>Whether objects share sheets of textures.</summary>
    public bool Atlas { get; init; } = true;

    /// <summary>Whether textures for far away are put together from the full ones.</summary>
    public bool Stitched { get; init; } = true;

    /// <summary>Whether objects are made for the level only 3D maps show.</summary>
    public bool Map { get; init; }

    /// <summary>Whether each season gets its own, when Seasons of Skyrim is installed.</summary>
    public bool Seasons { get; init; } = true;

    /// <summary>Whether lodlite's plugin shows large references, not the game.</summary>
    public bool LargeReferences { get; init; } = true;

    ToolKind? ILayerSettings.Tool => ToolKind.Lodlite;

    FileBuild ILayerSettings.Built => FileBuild.Together;

    /// <inheritdoc/>
    public bool Equals(LodliteSettings? other) => other is not null && Rest == other.Rest && LodSettings.SameWorlds(Worlds, other.Worlds);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Rest, Worlds?.Count);

    private (bool, bool, bool, int, bool, bool, bool, (bool, bool, bool)) Rest => (Terrain, VertexColors, Trees, TreeSize, Generated, Atlas, Stitched, (Map, Seasons, LargeReferences));
}
