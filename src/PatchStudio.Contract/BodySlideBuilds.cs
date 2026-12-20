// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A mesh BodySlide builds, with the outfits that build it.</summary>
/// <param name="Output">The mesh, relative to the data folder with forward slashes, without extension or weight.</param>
/// <param name="Outfits">The outfits (slider sets) building it, by name.</param>
public sealed record BodySlideOutput(string Output, IReadOnlyList<string> Outfits);

/// <summary>BodySlide's outfits as built into the modlist's output mod, outside any project.</summary>
/// <param name="OutputMod">The mod holding the most meshes an outfit builds; null when none holds any.</param>
/// <param name="Missing">Meshes the output mod lacks and no other mod gives, which the game cannot find.</param>
/// <param name="Shipped">Meshes the output mod lacks that another mod gives, as a mod ships its outfits unshaped.</param>
/// <param name="NoSource">Outfits whose mesh to build from the modlist lacks, so BodySlide cannot build them.</param>
/// <param name="Leftovers">Meshes in the output mod no outfit builds, relative to the data folder.</param>
public sealed record BodySlideBuilds(
    string? OutputMod, IReadOnlyList<BodySlideOutput> Missing, IReadOnlyList<BodySlideOutput> Shipped, IReadOnlyList<BodySlideOutput> NoSource, IReadOnlyList<string> Leftovers)
{
    /// <summary>The data files it was read from, relative to the data folder; another reading is due once one of them changes.</summary>
    public IReadOnlyList<string> Files { get; init; } = [];

    /// <summary>The folders whose files, nested, it was read from, relative to the data folder.</summary>
    public IReadOnlyList<string> Folders { get; init; } = [];
}
