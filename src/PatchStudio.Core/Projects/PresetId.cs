// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Tells a BodySlide preset from every other; two mods can give presets of their own the same name.</summary>
/// <param name="File">The file that holds it, under <c>SliderPresets</c>, with forward slashes.</param>
/// <param name="Name">Its name.</param>
public sealed record PresetId(string File, string Name)
{
    /// <inheritdoc/>
    public bool Equals(PresetId? other) => other is not null && File.Equals(other.File, StringComparison.OrdinalIgnoreCase) && Name == other.Name;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(File), StringComparer.Ordinal.GetHashCode(Name));
}
