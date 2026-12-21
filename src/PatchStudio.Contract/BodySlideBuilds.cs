// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>An outfit BodySlide builds: one slider set.</summary>
/// <param name="File">The slider set file it is in, relative to BodySlide's slider sets folder.</param>
/// <param name="Name">Its name.</param>
public sealed record BodySlideSet(string File, string Name);

/// <summary>A mesh BodySlide builds, with the outfits that build it.</summary>
/// <param name="Output">The mesh, relative to the data folder with forward slashes, without extension or weight.</param>
/// <param name="Outfits">The outfits (slider sets) building it, by name.</param>
public sealed record BodySlideOutput(string Output, IReadOnlyList<string> Outfits);

/// <summary>BodySlide's outfits as built into the modlist's output mods, outside any project.</summary>
/// <param name="OutputMods">The mods BodySlide built into: each holds the meshes the outfits of two or more other mods build; the one holding the most
/// first.</param>
/// <param name="Missing">Meshes no mod gives, which the game cannot find.</param>
/// <param name="Shipped">Meshes no output mod holds that another mod gives, as a mod ships its outfits unshaped.</param>
/// <param name="NoSource">Outfits whose mesh to build from the modlist lacks, so BodySlide cannot build them.</param>
/// <param name="Leftovers">Meshes in the output mods no outfit builds, relative to the data folder.</param>
public sealed record BodySlideBuilds(
    IReadOnlyList<string> OutputMods, IReadOnlyList<BodySlideOutput> Missing, IReadOnlyList<BodySlideOutput> Shipped, IReadOnlyList<BodySlideOutput> NoSource, IReadOnlyList<string> Leftovers)
{
    /// <summary>The data files it was read from, relative to the data folder; another reading is due once one of them changes.</summary>
    public IReadOnlyList<string> Files { get; init; } = [];

    /// <summary>The outfits building each mesh, by the mesh relative to the data folder with forward slashes, found ignoring case.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<BodySlideSet>> Builders { get; init; } = new Dictionary<string, IReadOnlyList<BodySlideSet>>();

    /// <summary>The meshes an outfit builds that the game takes from an output mod, relative to the data folder, found ignoring case.</summary>
    public IReadOnlySet<string> BuiltMeshes { get; init; } = new HashSet<string>();

    /// <summary>The folders whose files, nested, it was read from, relative to the data folder.</summary>
    public IReadOnlyList<string> Folders { get; init; } = [];
}
