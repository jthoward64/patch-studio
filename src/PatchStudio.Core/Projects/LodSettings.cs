// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>How a DynDOLOD layer makes distant detail; only what differs from the presets DynDOLOD has.</summary>
public sealed record LodSettings
{
    /// <summary>Everything as the presets have it.</summary>
    public static LodSettings Default { get; } = new();

    /// <summary>Low, Medium or High; null for that of the preset.</summary>
    public string? Quality { get; init; }

    /// <summary>The editor IDs of the worlds it makes it for; null for those of the preset.</summary>
    public IReadOnlyList<string>? Worlds { get; init; }

    /// <summary>DynDOLOD's other options, by the name its presets have for them.</summary>
    public IReadOnlyDictionary<string, string> Options { get; init; } = new Dictionary<string, string>();

    /// <summary>TexGen's options, by the name its presets have for them.</summary>
    public IReadOnlyDictionary<string, string> TexGen { get; init; } = new Dictionary<string, string>();

    /// <summary>The mesh rules, as its presets have them; null for those of the preset or the quality.</summary>
    public IReadOnlyList<string>? Rules { get; init; }

    /// <summary>The options that choose among the rules a quality has.</summary>
    internal static IReadOnlyList<string> Choosing { get; } = ["LoadCandles", "LoadFXGlow"];

    /// <summary>Whether DynDOLOD loads the same rules for both.</summary>
    public bool LoadsAs(LodSettings other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Quality == other.Quality && Choosing.All(o => Options.GetValueOrDefault(o) == other.Options.GetValueOrDefault(o));
    }

    /// <inheritdoc/>
    public bool Equals(LodSettings? other) =>
        other is not null && Quality == other.Quality && Same(Options, other.Options) && Same(TexGen, other.TexGen)
        && Same(Worlds, other.Worlds)
        && (Rules is null ? other.Rules is null : other.Rules is not null && Rules.SequenceEqual(other.Rules));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Quality, Worlds?.Count, Options.Count, TexGen.Count, Rules?.Count);

    internal static bool Same(IReadOnlyList<string>? a, IReadOnlyList<string>? b) =>
        a is null ? b is null : b is not null && a.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(b);

    internal static bool Same(IReadOnlyDictionary<string, string> a, IReadOnlyDictionary<string, string> b) =>
        a.Count == b.Count && a.All(o => b.TryGetValue(o.Key, out var value) && value == o.Value);
}
