// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>An outfit BodySlide can build.</summary>
/// <param name="Id">Which it is.</param>
/// <param name="Output">The mesh it builds, relative to the data folder with forward slashes, without extension or weight; outfits with the same one exclude each
/// other, in any case.</param>
/// <param name="Weights">Whether it builds a mesh for each end of the weight slider.</param>
/// <param name="Morphs">Whether it builds a morph file when asked to.</param>
/// <param name="Zaps">The parts of it the user can take away.</param>
/// <param name="Mesh">The mesh it is made from, relative to the data folder; null when the modlist lacks it, and nothing can be built.</param>
/// <param name="Data">The files with what its sliders do, relative to the data folder.</param>
/// <param name="Missing">Those of them the modlist lacks, whose sliders BodySlide leaves out without a word.</param>
public sealed record Outfit(
    OutfitId Id, string Output, bool Weights, bool Morphs, IReadOnlyList<Zap> Zaps, string? Mesh, IReadOnlyList<string> Data, IReadOnlyList<string> Missing)
{
    /// <summary>Another once anything of it in its file changes, or of the projects it is linked to in theirs.</summary>
    public string Definition { get; init; } = "";

    /// <summary>The body it is made for, as well as its project tells; null when it does not.</summary>
    public BodyType? Body { get; init; }

    /// <summary>The slider set files of its base projects, and of the add-ons BodySlide adds to it, relative to the data folder.</summary>
    public IReadOnlyList<string> LinkedProjects { get; init; } = [];

    /// <summary>The meshes and slider data of those projects, relative to the data folder.</summary>
    public IReadOnlyList<string> LinkedFiles { get; init; } = [];

    /// <summary>The base project BodySlide does not find, whose part it builds as it was saved; null when it finds all.</summary>
    public string? MissingBase { get; init; }

    /// <summary>The files a build writes, relative to the data folder.</summary>
    /// <param name="morphs">Whether morphs are built.</param>
    public IEnumerable<string> Files(bool morphs)
    {
        string[] meshes = Weights ? [$"{Output}_0.nif", $"{Output}_1.nif"] : [$"{Output}.nif"];
        return morphs && Morphs ? [.. meshes, $"{Output}.tri"] : meshes;
    }
}
