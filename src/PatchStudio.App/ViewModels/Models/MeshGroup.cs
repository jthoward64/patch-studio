// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Models;

/// <summary>A record's meshes of one kind, such as all it puts on a woman of one race, drawn together as the game draws them.</summary>
/// <param name="Kind">What they are.</param>
/// <param name="Files">The meshes, in the record's order.</param>
/// <param name="Worn">Whether the game puts them on whoever wears the record.</param>
internal sealed record MeshGroup(MeshChoice Kind, IReadOnlyList<ModelFile> Files, bool Worn)
{
    /// <returns>The meshes grouped by kind and by whether they are worn, in the order each group first comes.</returns>
    /// <param name="files">A record's meshes.</param>
    public static IReadOnlyList<MeshGroup> Of(IReadOnlyList<ModelFile> files) =>
        [.. files.GroupBy(f => (Kind: MeshChoice.Of(f), f.Worn)).Select(g => new MeshGroup(g.Key.Kind, [.. g], g.Key.Worn))];

    /// <summary>Whom they are for; null for a ground or other model.</summary>
    public MaleFemaleGender? Sex => Kind.Sex;

    /// <summary>Such as <c>Female</c> for what the usual wearer wears, <c>Male (Khajiit)</c> for another race's, or <c>Ground</c>.</summary>
    public string Label => Kind.Part switch
    {
        ModelPart.Ground => Strings.ModelGround,
        ModelPart.Head => Strings.ModelHead,
        ModelPart.Addon when (Sex == MaleFemaleGender.Female ? Strings.SexFemale : Strings.SexMale) is var sex =>
            Worn || Kind.Race is not { Length: > 0 } race ? sex : Punctuation.Qualified(sex, race.EndsWith("Race", StringComparison.Ordinal) ? race[..^4] : race),
        _ => Strings.ModelModel,
    };

    /// <summary>Whether any of them has a mesh for each end of the weight slider.</summary>
    public bool HasWeights => Files.Any(f => f.LowPath is not null);

    /// <summary>The meshes' paths, a line each.</summary>
    public string Paths => string.Join('\n', Files.Select(f => f.Path));

    public bool Equals(MeshGroup? other) => other is not null && Kind == other.Kind && Worn == other.Worn && Files.SequenceEqual(other.Files);

    public override int GetHashCode() => HashCode.Combine(Kind, Worn, Files.Count);
}
