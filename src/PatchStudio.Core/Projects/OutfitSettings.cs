// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>How a custom BodySlide layer has one outfit built.</summary>
public sealed record OutfitSettings
{
    /// <summary>The body shape it starts from; null for the outfit's own.</summary>
    public PresetId? Preset { get; init; }

    /// <summary>Whether the file that lets the game change the shape is built too.</summary>
    public bool Morphs { get; init; }

    /// <summary>The sliders the user set, by name; any other is as the preset or the outfit has it.</summary>
    public IReadOnlyDictionary<string, SliderValue> Sliders { get; init; } = new Dictionary<string, SliderValue>(StringComparer.Ordinal);

    /// <summary>Whether each zap the user set is on, by name; any other is as the preset or the outfit has it.</summary>
    public IReadOnlyDictionary<string, bool> Zaps { get; init; } = new Dictionary<string, bool>(StringComparer.Ordinal);

    /// <inheritdoc/>
    public bool Equals(OutfitSettings? other) =>
        other is not null && Morphs == other.Morphs && Equals(Preset, other.Preset) && Same(Sliders, other.Sliders) && Same(Zaps, other.Zaps);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Morphs, Preset, Sliders.Count, Zaps.Count);

    private static bool Same<T>(IReadOnlyDictionary<string, T> one, IReadOnlyDictionary<string, T> other) =>
        one.Count == other.Count && one.All(v => other.TryGetValue(v.Key, out var value) && EqualityComparer<T>.Default.Equals(value, v.Value));
}
