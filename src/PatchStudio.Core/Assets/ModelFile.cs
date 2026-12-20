// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Assets;

public enum ModelPart
{
    Ground,
    Model,
    Addon,

    /// <summary>An NPC's FaceGen head, its head parts shaped into one mesh.</summary>
    Head,
}

/// <param name="Part">Which model of the record.</param>
/// <param name="Path">Relative to the data folder, such as <c>Meshes/armor/iron/cuirass_1.nif</c>.</param>
/// <param name="Skeleton">The skeleton the game wears the model on, relative to the data folder; null when none is known.</param>
/// <param name="Sex">Whom an armor addon's model is for; null for a model worn by neither, such as a ground model.</param>
public sealed record ModelFile(ModelPart Part, string Path, string? Skeleton = null, MaleFemaleGender? Sex = null)
{
    /// <summary>For an <see cref="ModelPart.Addon"/>, the armor addon's editor ID.</summary>
    public string? Addon { get; init; }

    /// <summary>For an <see cref="ModelPart.Addon"/>, the editor ID of the race the armor addon is for.</summary>
    public string? Race { get; init; }

    /// <summary>Its mesh at the lowest weight, relative to the data folder, where <see cref="Path"/> is only that at the highest; null where it is one mesh or that is not told.</summary>
    public string? LowPath { get; init; }

    /// <summary>A mod whose own copy of it, and of the textures it names, is read where it has one, enabled or not, as a face mod's
    /// FaceGen is; null for the copies the game loads.</summary>
    public string? Mod { get; init; }

    /// <summary>For a <see cref="ModelPart.Head"/>, its NPC's weight from 0 to 100, which its body is drawn at first; null where the game
    /// shapes bodies otherwise.</summary>
    public float? Weight { get; init; }

    /// <summary>Whether the game puts it on the wearer the item is measured on.</summary>
    public bool Worn { get; init; }

    /// <summary>Meshes drawn with it in the same space, relative to the data folder, such as the mods a power armor piece is built from.</summary>
    public IReadOnlyList<string> Attachments { get; init; } = [];

    /// <summary>What the armor addon changes on the mesh's shapes' textures and materials.</summary>
    public IReadOnlyList<ShapeSwap> Swaps { get; init; } = [];

    /// <summary>Equal when every part is, its lists compared item by item.</summary>
    public bool Equals(ModelFile? other) =>
        other is not null && Part == other.Part && Addon == other.Addon && Worn == other.Worn && LowPath == other.LowPath && Mod == other.Mod && Weight == other.Weight
        && Key([this]) == Key([other]);

    public override int GetHashCode() => HashCode.Combine(Part, Path, Sex, Addon, Mod);

    /// <summary>What of a set of meshes a cast reads: the files, the skeleton each is placed on, what is drawn with them and what their shapes are drawn with; equal for sets that cast alike.</summary>
    public static string Key(IEnumerable<ModelFile> files) =>
        string.Join("|", files.Select(f => $"{f.Path}>{f.Skeleton}>{f.Sex}>{string.Join(",", f.Attachments)}>{string.Join(";", f.Swaps.Select(s => s.Key))}"));
}
