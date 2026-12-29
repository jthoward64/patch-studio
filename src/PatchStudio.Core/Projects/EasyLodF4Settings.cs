// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>How an EasyLODF4 layer makes distant terrain, objects and grass.</summary>
public sealed record EasyLodF4Settings : ILayerSettings
{
    /// <summary>As EasyLODF4 starts, for every world, with no save.</summary>
    public static EasyLodF4Settings Default { get; } = new();

    /// <summary>The sizes textures in the sheet can be kept at; 0 for no sheet.</summary>
    public static IReadOnlyList<int> TextureSizes { get; } = [0, 256, 512, 1024];

    /// <summary>The units there can be between grass cards.</summary>
    public static IReadOnlyList<int> GrassSpacings { get; } = [512, 384, 256, 192, 128];

    /// <summary>How thickly a grass card can be filled.</summary>
    public static IReadOnlyList<double> GrassFullnesses { get; } = [0.5, 1, 1.5, 2, 3, 4];

    /// <summary>How many times as tall as it is grass can be drawn.</summary>
    public static IReadOnlyList<double> GrassHeights { get; } = [0.75, 1, 1.25, 1.5, 1.75, 2, 2.5];

    /// <summary>The editor IDs of the worlds it makes it for; null for every one that can have it.</summary>
    public IReadOnlyList<string>? Worlds { get; init; }

    public bool Terrain { get; init; } = true;

    public bool Objects { get; init; } = true;

    /// <summary>Whether large objects without a model for far away get one made from their own.</summary>
    public bool Generated { get; init; } = true;

    /// <summary>How detailed those are.</summary>
    public GeneratedDetail Detail { get; init; } = GeneratedDetail.High;

    /// <summary>The largest a texture is kept at in the sheet objects share, one of <see cref="TextureSizes"/>.</summary>
    public int TextureSize { get; init; } = 512;

    public bool Grass { get; init; } = true;

    /// <summary>One of <see cref="GrassSpacings"/>.</summary>
    public int GrassSpacing { get; init; } = 256;

    /// <summary>One of <see cref="GrassFullnesses"/>.</summary>
    public double GrassFullness { get; init; } = 1;

    /// <summary>One of <see cref="GrassHeights"/>.</summary>
    public double GrassHeight { get; init; } = 1;

    /// <summary>Whether the ground under thick grass gets a flat carpet of it.</summary>
    public bool GrassCarpet { get; init; } = true;

    /// <summary>Whether rubble placed as grass is made too.</summary>
    public bool GrassDebris { get; init; }

    /// <summary>The save whose quests and scrapping it follows; null for none.</summary>
    public string? Save { get; init; }

    /// <summary>Whether what the player built in settlements is made, which needs a save.</summary>
    public bool Settlements { get; init; } = true;

    ToolKind? ILayerSettings.Tool => ToolKind.EasyLodF4;

    FileBuild ILayerSettings.Built => FileBuild.Together;

    /// <inheritdoc/>
    public bool Equals(EasyLodF4Settings? other) => other is not null && Rest == other.Rest && LodSettings.SameWorlds(Worlds, other.Worlds);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Rest, Worlds?.Count);

    private (bool, bool, bool, GeneratedDetail, int, (bool, int, double, double, bool, bool), string?, bool) Rest =>
        (Terrain, Objects, Generated, Detail, TextureSize, (Grass, GrassSpacing, GrassFullness, GrassHeight, GrassCarpet, GrassDebris), Save, Settlements);
}
