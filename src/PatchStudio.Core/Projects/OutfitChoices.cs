// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>What a BodySlide layer has built, and how; the files it comes to are worked out with the layers around it.</summary>
public sealed record OutfitChoices : ILayerSettings
{
    /// <summary>Nothing chosen.</summary>
    public static OutfitChoices None { get; } = new();

    /// <summary>A custom layer without outfits.</summary>
    public static OutfitChoices NoneCustom { get; } = new() { Custom = new Dictionary<OutfitId, OutfitSettings>() };

    /// <summary>The groups whose outfits are built, whichever those are when they are.</summary>
    public IReadOnlySet<string> Groups { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>The body types whose outfits are built, whichever groups those are in.</summary>
    public IReadOnlySet<BodyType> Bodies { get; init; } = new HashSet<BodyType>();

    /// <summary>Outfits chosen by themselves, which win over those of groups and body types where both write one file.</summary>
    public IReadOnlySet<OutfitId> Outfits { get; init; } = new HashSet<OutfitId>();

    /// <summary>The body shape they are built in; null while none is chosen.</summary>
    public PresetId? Preset { get; init; }

    /// <summary>Whether the files that let the game change the shape are built too.</summary>
    public bool Morphs { get; init; }

    /// <summary>The outfits of a custom layer, each with settings of its own, in place of all of the above; null for a layer that builds groups in one shape.</summary>
    public IReadOnlyDictionary<OutfitId, OutfitSettings>? Custom { get; init; }

    ToolKind? ILayerSettings.Tool => ToolKind.BodySlide;

    FileBuild ILayerSettings.Built => FileBuild.Apart;

    /// <inheritdoc/>
    public bool Equals(OutfitChoices? other) =>
        other is not null && Morphs == other.Morphs && Equals(Preset, other.Preset) && Groups.SetEquals(other.Groups) && Bodies.SetEquals(other.Bodies) && Outfits.SetEquals(other.Outfits)
        && Custom?.Count == other.Custom?.Count && (Custom is null || Custom.All(c => other.Custom!.TryGetValue(c.Key, out var settings) && settings == c.Value));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Morphs, Preset, Groups.Count, Bodies.Count, Outfits.Count, Custom?.Count);
}
