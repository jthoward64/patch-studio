// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>Where a form of the project's own stands in its exported plugins.</summary>
/// <param name="Part">Which plugin: 0 for the first, named after the output, 1 for the second, and so on.</param>
/// <param name="Id">Its ID in that plugin.</param>
public sealed record PartId(int Part, uint Id);

/// <summary>Where the project's own forms stand in its exported plugins, each fixed once an export carries it; one for a form the project no longer
/// has is retired, kept so no other form takes its place, until reclaimed.</summary>
/// <param name="Records">The records the project creates, by the local ID of their placeholder FormKey.</param>
/// <param name="Keywords">The keywords no plugin defines that exports define, by editor ID.</param>
public sealed record IdRegistry(IReadOnlyDictionary<uint, PartId> Records, IReadOnlyDictionary<string, PartId> Keywords)
{
    public static IdRegistry Empty { get; } = new(new Dictionary<uint, PartId>(), new Dictionary<string, PartId>(StringComparer.OrdinalIgnoreCase));

    /// <summary>The editor ID each record had when an export placed it, by its local ID; a record placed without one is absent.</summary>
    public IReadOnlyDictionary<uint, string> EditorIds { get; init; } = new Dictionary<uint, string>();

    /// <summary>Every place taken, retired ones included.</summary>
    public IReadOnlySet<PartId> Taken => Records.Values.Concat(Keywords.Values).ToHashSet();

    /// <summary>This registry with the places an export gave forms it had none for; a form keeps the place it has.</summary>
    public IdRegistry With(IdRegistry placed) => new(
        Records.Concat(placed.Records.Where(r => !Records.ContainsKey(r.Key))).ToDictionary(),
        Keywords.Concat(placed.Keywords.Where(k => !Keywords.ContainsKey(k.Key))).ToDictionary(StringComparer.OrdinalIgnoreCase))
    {
        EditorIds = EditorIds.Concat(placed.EditorIds.Where(e => !Records.ContainsKey(e.Key))).ToDictionary(),
    };

    /// <summary>The local IDs of the records placed whose places a form of the project no longer holds, by the editor ID each had.</summary>
    /// <param name="created">The local IDs of the records the project creates.</param>
    public IReadOnlyDictionary<string, uint> Retired(IReadOnlySet<uint> created) =>
        EditorIds.Where(e => !created.Contains(e.Key)).GroupBy(e => e.Value, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Min(e => e.Key), StringComparer.Ordinal);

    /// <summary>This registry without its retired places, so new forms may take them.</summary>
    /// <param name="records">The local IDs of the records the project creates.</param>
    /// <param name="keywords">The editor IDs of the keywords the project gives that no plugin defines.</param>
    public IdRegistry Reclaimed(IReadOnlySet<uint> records, IReadOnlySet<string> keywords) => new(
        Records.Where(r => records.Contains(r.Key)).ToDictionary(),
        Keywords.Where(k => keywords.Contains(k.Key)).ToDictionary(StringComparer.OrdinalIgnoreCase))
    {
        EditorIds = EditorIds.Where(e => records.Contains(e.Key)).ToDictionary(),
    };

    /// <summary>Whether both hold the same places.</summary>
    public bool SameAs(IdRegistry other) =>
        Records.Count == other.Records.Count && Records.All(r => other.Records.TryGetValue(r.Key, out var place) && place == r.Value)
        && Keywords.Count == other.Keywords.Count && Keywords.All(k => other.Keywords.TryGetValue(k.Key, out var place) && place == k.Value)
        && EditorIds.Count == other.EditorIds.Count && EditorIds.All(e => other.EditorIds.TryGetValue(e.Key, out var editorId) && editorId == e.Value);
}
