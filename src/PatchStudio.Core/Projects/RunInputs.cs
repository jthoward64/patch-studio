// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Projects;

/// <summary>What a run read, each part by its fingerprint when the run read it.</summary>
/// <param name="Below">What the run read of the modlist and the layers below it as a whole; null for a run that read only files, such as an import.</param>
/// <param name="Files">Each file read or looked for, by fingerprint: its mod and stamp; empty when absent.</param>
/// <param name="Listings">Each folder listed, by a hash of what it held.</param>
/// <param name="Asked">Each record asked about, by fingerprint: its winning plugin, that plugin's stamp and the Edits the layers below make on it.</param>
public sealed record RunInputs(
    BelowInputs? Below, IReadOnlyDictionary<string, string> Files, IReadOnlyDictionary<string, string> Listings, IReadOnlyDictionary<FormKey, string> Asked)
{
    /// <summary>Inputs of a run that recorded none.</summary>
    public static RunInputs None { get; } =
        new(null, new Dictionary<string, string>(), new Dictionary<string, string>(), new Dictionary<FormKey, string>());

    /// <summary>These inputs with what a newer run of some of the records read: its fingerprints of the whole, files and folders added, and the records it
    /// asked about again taking its fingerprints.</summary>
    /// <param name="newer">What the newer run read, its whole worked out for every type these inputs read too.</param>
    /// <param name="again">The records the newer run was asked about.</param>
    public RunInputs With(RunInputs newer, IReadOnlySet<FormKey> again) => new(
        newer.Below ?? Below, Merged(Files, newer.Files), Merged(Listings, newer.Listings),
        Asked.Where(a => !again.Contains(a.Key)).Concat(newer.Asked).ToDictionary(a => a.Key, a => a.Value));

    private static Dictionary<TKey, string> Merged<TKey>(IReadOnlyDictionary<TKey, string> older, IReadOnlyDictionary<TKey, string> newer)
        where TKey : notnull
    {
        var merged = older.ToDictionary(p => p.Key, p => p.Value, older is Dictionary<TKey, string> d ? d.Comparer : null);
        foreach (var (key, value) in newer)
        {
            merged[key] = value;
        }
        return merged;
    }

    /// <summary>Whether the inputs are the same.</summary>
    public bool SameAs(RunInputs other) =>
        Below == other.Below && Same(Files, other.Files) && Same(Listings, other.Listings) && Same(Asked, other.Asked);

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
