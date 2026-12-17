// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>Files built together, which count whole or not at all.</summary>
/// <param name="Recipe">Tells what they were made from and how; another once they would come out otherwise.</param>
/// <param name="Files">The files, by path in the data folder with forward slashes.</param>
public sealed record BuiltPart(string Recipe, IReadOnlyDictionary<string, LayerFile> Files)
{
    /// <inheritdoc/>
    public bool Equals(BuiltPart? other) =>
        other is not null && Recipe == other.Recipe && Files.Count == other.Files.Count && Files.All(f => other.Files.TryGetValue(f.Key, out var file) && file == f.Value);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Recipe, Files.Count);
}
