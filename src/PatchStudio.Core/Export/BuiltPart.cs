// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>Files built together, which count whole or not at all.</summary>
/// <param name="Recipe">Tells what they were made from and how; another once they would come out otherwise.</param>
/// <param name="Files">The files, by path in the data folder with forward slashes; none when making them was tried and gave nothing.</param>
public sealed record BuiltPart(string Recipe, IReadOnlyDictionary<string, LayerFile> Files)
{
    /// <summary>The ID of the layer that has them built.</summary>
    public string Layer { get; init; } = "";

    /// <summary>The recipe that last failed, which left the files as they were; null for none.</summary>
    public string? Failed { get; init; }

    /// <summary>The key of the one part a layer has that counts whole, such as PGPatcher's, whose meshes refer to each other and to its records.</summary>
    public static string KeyOf(string layer) => "layer:" + layer;

    /// <summary>Files just built, read once each.</summary>
    /// <param name="recipe">As <see cref="Recipe"/>.</param>
    /// <param name="folder">The folder they are in, laid out like the data folder.</param>
    /// <param name="files">Their paths in it.</param>
    public static BuiltPart Of(string recipe, string folder, IEnumerable<string> files) =>
        new(recipe, files.ToDictionary(f => f, f => LayerFile.Of(Path.Combine(folder, f)), StringComparer.OrdinalIgnoreCase));

    /// <inheritdoc/>
    public bool Equals(BuiltPart? other) =>
        other is not null && Recipe == other.Recipe && Layer == other.Layer && Failed == other.Failed && Files.Count == other.Files.Count && Files.All(f => other.Files.TryGetValue(f.Key, out var file) && file == f.Value);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Recipe, Files.Count);
}
