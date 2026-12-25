// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>How a grass cache layer makes the cache.</summary>
public sealed record GrassSettings : ILayerSettings
{
    /// <summary>Smooth, for the worlds <c>GrassControl.ini</c> tells, with no graphics card needed.</summary>
    public static GrassSettings Default { get; } = new();

    /// <summary>The editor IDs of the worlds it makes it for; null for those <c>GrassControl.ini</c> tells.</summary>
    public IReadOnlyList<string>? Worlds { get; init; }

    /// <summary>Whether grass grows where the game would grow it, in blocks, in place of following the painted ground.</summary>
    public bool AsInGame { get; init; }

    /// <summary>Whether the graphics card finds the grass inside objects, when it can.</summary>
    public bool OnGraphicsCard { get; init; }

    ToolKind? ILayerSettings.Tool => ToolKind.GrassCache;

    FileBuild ILayerSettings.Built => FileBuild.Together;

    /// <inheritdoc/>
    public bool Equals(GrassSettings? other) =>
        other is not null && AsInGame == other.AsInGame && OnGraphicsCard == other.OnGraphicsCard && LodSettings.SameWorlds(Worlds, other.Worlds);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Worlds?.Count, AsInGame, OnGraphicsCard);
}
