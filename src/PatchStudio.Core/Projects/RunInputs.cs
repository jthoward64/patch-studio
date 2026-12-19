// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Projects;

/// <summary>What a run read, each part by its fingerprint when the run read it.</summary>
/// <param name="Below">What the run read of the modlist and the layers below it as a whole; null for a run that read only files, such as an import.</param>
/// <param name="Files">Each file read or looked for, by fingerprint: its mod and stamp; empty when absent.</param>
/// <param name="Listings">Each folder listed, by a hash of its files and their stamps; one whose own files alone count ends in <c>*</c>.</param>
/// <param name="Asked">Each record asked about.</param>
public sealed record RunInputs(
    BelowInputs? Below, IReadOnlyDictionary<string, string> Files, IReadOnlyDictionary<string, string> Listings, IReadOnlySet<FormKey> Asked)
{
    /// <summary>Whether the files read and folders listed were those the layers below leave over the modlist's, as a tool sees them.</summary>
    public bool OverLayers { get; init; }

    /// <summary>A fingerprint of the layer's own settings as it ran; null for a layer with none.</summary>
    public string? Settings { get; init; }

    /// <summary>Inputs of a run that recorded none.</summary>
    public static RunInputs None { get; } =
        new(null, new Dictionary<string, string>(), new Dictionary<string, string>(), new HashSet<FormKey>());

    /// <summary>Whether the inputs are the same.</summary>
    public bool SameAs(RunInputs other) =>
        Below == other.Below && OverLayers == other.OverLayers && Settings == other.Settings && Same(Files, other.Files) && Same(Listings, other.Listings) && Asked.SetEquals(other.Asked);

    private static bool Same<TKey>(IReadOnlyDictionary<TKey, string> a, IReadOnlyDictionary<TKey, string> b) =>
        a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var v) && v == p.Value);
}

/// <summary>What a run read of the modlist and the layers below it as a whole, each part by its fingerprint.</summary>
/// <param name="Types">The types of the records it read; every type when null.</param>
/// <param name="Plugins">The load order: each active plugin in order with its stamp.</param>
/// <param name="Frameworks">The rule files installed for the runtime frameworks that change records of <paramref name="Types"/>.</param>
/// <param name="Layers">The Edits the enabled layers below make on records of <paramref name="Types"/>, layer by layer.</param>
public sealed record BelowInputs(IReadOnlySet<string>? Types, string Plugins, string Frameworks, string Layers)
{
    /// <inheritdoc/>
    public bool Equals(BelowInputs? other) =>
        other is not null && Plugins == other.Plugins && Frameworks == other.Frameworks && Layers == other.Layers
        && (Types is null ? other.Types is null : other.Types is not null && Types.SetEquals(other.Types));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Plugins, Frameworks, Layers);
}
