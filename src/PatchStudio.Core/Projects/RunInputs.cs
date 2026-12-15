// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Projects;

/// <summary>What a run read, each input with its fingerprint when the run read it, and which inputs each record it was asked about read.</summary>
/// <param name="Forms">Each record read, by fingerprint: its winning plugin, that plugin's stamp and the project's Edits on it; empty when absent.</param>
/// <param name="Files">Each file read or looked for, by fingerprint: its mod and stamp; empty when absent.</param>
/// <param name="Listings">Each folder listed, by a hash of what it held.</param>
/// <param name="LoadOrder">A hash of the load order, when anything read the load order as a whole; null when nothing did.</param>
/// <param name="Asked">What reading each record asked about took.</param>
public sealed record RunInputs(
    IReadOnlyDictionary<FormKey, string> Forms, IReadOnlyDictionary<string, string> Files, IReadOnlyDictionary<string, string> Listings, string? LoadOrder,
    IReadOnlyDictionary<FormKey, AskedInputs> Asked)
{
    /// <summary>Inputs of a run that recorded none, such as an import.</summary>
    public static RunInputs None { get; } = new(
        new Dictionary<FormKey, string>(), new Dictionary<string, string>(), new Dictionary<string, string>(), null, new Dictionary<FormKey, AskedInputs>());

    /// <summary>These inputs with the records asked about again taking what the newer run read, each fingerprint as the newer run took it.</summary>
    /// <param name="newer">What the newer run read.</param>
    /// <param name="again">The records the newer run was asked about.</param>
    public RunInputs With(RunInputs newer, IReadOnlySet<FormKey> again) => new(
        Merged(Forms, newer.Forms), Merged(Files, newer.Files), Merged(Listings, newer.Listings), newer.LoadOrder ?? LoadOrder,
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
        LoadOrder == other.LoadOrder && Same(Forms, other.Forms) && Same(Files, other.Files) && Same(Listings, other.Listings)
        && Asked.Count == other.Asked.Count && Asked.All(a => other.Asked.TryGetValue(a.Key, out var o) && a.Value.SameAs(o));

    private static bool Same<TKey>(IReadOnlyDictionary<TKey, string> a, IReadOnlyDictionary<TKey, string> b) =>
        a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var v) && v == p.Value);
}

/// <summary>What asking about one record read.</summary>
public sealed record AskedInputs(IReadOnlyList<FormKey> Forms, IReadOnlyList<string> Files, IReadOnlyList<string> Listings, bool LoadOrder)
{
    /// <summary>Whether the inputs are the same.</summary>
    public bool SameAs(AskedInputs other) =>
        LoadOrder == other.LoadOrder && Forms.SequenceEqual(other.Forms) && Files.SequenceEqual(other.Files) && Listings.SequenceEqual(other.Listings);
}
