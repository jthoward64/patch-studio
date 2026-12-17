// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>What a BodySlide layer has built, and how; the files it comes to are worked out with the layers around it.</summary>
public sealed record OutfitChoices
{
    /// <summary>Nothing chosen.</summary>
    public static OutfitChoices None { get; } = new();

    /// <summary>The groups whose outfits are built, whichever those are when they are.</summary>
    public IReadOnlySet<string> Groups { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Outfits chosen by themselves, which win over those of groups where both write one file.</summary>
    public IReadOnlySet<OutfitId> Outfits { get; init; } = new HashSet<OutfitId>();

    /// <summary>The body shape they are built in; null while none is chosen.</summary>
    public PresetId? Preset { get; init; }

    /// <summary>Whether the files that let the game change the shape are built too.</summary>
    public bool Morphs { get; init; }

    /// <summary>Whether each zap the user set is on, by outfit; any other is as the preset or the outfit has it.</summary>
    public IReadOnlyDictionary<OutfitId, IReadOnlyDictionary<string, bool>> Zaps { get; init; } = new Dictionary<OutfitId, IReadOnlyDictionary<string, bool>>();

    /// <inheritdoc/>
    public bool Equals(OutfitChoices? other) =>
        other is not null && Morphs == other.Morphs && Equals(Preset, other.Preset) && Groups.SetEquals(other.Groups) && Outfits.SetEquals(other.Outfits)
        && Zaps.Count == other.Zaps.Count
        && Zaps.All(z => other.Zaps.TryGetValue(z.Key, out var zaps) && zaps.Count == z.Value.Count && z.Value.All(v => zaps.TryGetValue(v.Key, out var on) && on == v.Value));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Morphs, Preset, Groups.Count, Outfits.Count, Zaps.Count);
}
