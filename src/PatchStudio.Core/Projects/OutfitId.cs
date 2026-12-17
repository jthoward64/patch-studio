// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Tells an outfit from every other; two mods can give outfits of their own the same name.</summary>
/// <param name="File">The file that defines it, under <c>SliderSets</c>, with forward slashes.</param>
/// <param name="Name">Its name.</param>
public sealed record OutfitId(string File, string Name)
{
    /// <inheritdoc/>
    public bool Equals(OutfitId? other) =>
        other is not null && File.Equals(other.File, StringComparison.OrdinalIgnoreCase) && Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(File), StringComparer.OrdinalIgnoreCase.GetHashCode(Name));
}
