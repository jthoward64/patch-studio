// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Sets;

/// <summary>A role of an outfit to make: its alternatives, one worn, each one piece or several worn together.</summary>
/// <param name="Alternatives">The alternatives.</param>
/// <param name="ChanceNone">The chance in percent that none is worn.</param>
public sealed record TakenRole(IReadOnlyList<IReadOnlyList<FormKey>> Alternatives, byte ChanceNone = 0)
{
    /// <summary>A role of one piece, always worn.</summary>
    public static TakenRole Of(FormKey piece) => new([[piece]]);
}

/// <summary>An outfit to make: its editor ID, its roles, and the level it is picked from when joined with others.</summary>
public sealed record TakenOutfit(string EditorId, IReadOnlyList<TakenRole> Roles, short Level = 1);

public static class OutfitRecords
{
    /// <summary>The editor IDs of every record the plan makes.</summary>
    /// <param name="outfits">The outfits.</param>
    /// <param name="joined">The editor ID of the one outfit they are joined in; null to make each its own.</param>
    /// <param name="editorIds">A piece's editor ID.</param>
    public static IReadOnlyList<string> Names(IReadOnlyList<TakenOutfit> outfits, string? joined, Func<FormKey, string?> editorIds) =>
        [.. Layout(outfits, joined, editorIds).Select(m => m.EditorId)];

    /// <summary>
    /// The actions making each outfit an Outfit record of the project's own, in one step. A role with several alternatives or
    /// a chance of none is a leveled list picking one; an alternative of several pieces a list giving them all. Joined, each
    /// outfit is a list giving all it holds, and one outfit holds a list picking one of them by level.
    /// </summary>
    /// <param name="project">The project as it stands, whose free IDs they take.</param>
    /// <param name="release">The project's game.</param>
    /// <param name="outfits">The outfits.</param>
    /// <param name="joined">The editor ID of the one outfit they are joined in; null to make each its own.</param>
    /// <param name="editorIds">A piece's editor ID.</param>
    /// <returns>The Outfit records' FormKeys, in order, and the actions.</returns>
    public static (IReadOnlyList<FormKey> Made, IReadOnlyList<ProjectAction> Actions) Plan(
        Project project, GameRelease release, IReadOnlyList<TakenOutfit> outfits, string? joined, Func<FormKey, string?> editorIds)
    {
        var ids = StableAllocator.For(project, release);
        Dictionary<string, FormKey> made = [with(StringComparer.Ordinal)];
        List<FormKey> worn = [];
        List<ProjectAction> actions = [];
        foreach (var record in Layout(outfits, joined, editorIds))
        {
            var (key, created) = NewRecords.Plan(ids, record.Type, record.EditorId, null, new Dictionary<RecordLink, FormKey>());
            made[record.EditorId] = key;
            actions.AddRange(created);
            actions.AddRange(record.Entries.Select(e => new AddRule(new Edit(key, new DistributeItem(e.Piece ?? made[e.Made!], e.Level)))));
            if (record.UseAll)
            {
                actions.Add(new AddRule(new Edit(key, new SetRecordFlag(RecordFlagKind.UseAll, true))));
            }
            if (record.ChanceNone > 0)
            {
                actions.Add(new AddRule(new Edit(key, new SetField(RecordField.ChanceNone, record.ChanceNone))));
            }
            if (record.Type == "Outfit")
            {
                worn.Add(key);
            }
        }
        return (worn, actions);
    }

    private sealed record Entry(FormKey? Piece, string? Made, short Level = 1);

    private sealed record Record(string EditorId, string Type, IReadOnlyList<Entry> Entries, bool UseAll = false, byte ChanceNone = 0);

    // children before the records holding them
    private static List<Record> Layout(IReadOnlyList<TakenOutfit> outfits, string? joined, Func<FormKey, string?> editorIds)
    {
        ArgumentNullException.ThrowIfNull(outfits);
        List<Record> records = [];
        foreach (var outfit in outfits)
        {
            records.Add(new Record(outfit.EditorId, joined is null ? "Outfit" : "LeveledItem", Roles(outfit, editorIds, records), UseAll: joined is not null));
        }
        if (joined is not null)
        {
            var list = joined + "List";
            records.Add(new Record(list, "LeveledItem", [.. outfits.Select(o => new Entry(null, o.EditorId, o.Level))]));
            records.Add(new Record(joined, "Outfit", [new Entry(null, list)]));
        }
        return records;
    }

    private static List<Entry> Roles(TakenOutfit outfit, Func<FormKey, string?> editorIds, List<Record> records)
    {
        List<Entry> entries = [];
        HashSet<string> named = [with(StringComparer.Ordinal)];
        foreach (var (role, index) in outfit.Roles.Select((r, i) => (r, i)))
        {
            if (role is { Alternatives: [var only], ChanceNone: 0 })
            {
                entries.AddRange(only.Select(p => new Entry(p, null)));
                continue;
            }
            var stem = SetWords.Shared([.. role.Alternatives.SelectMany(a => a).Select(editorIds)], pieces: true, besides: outfit.EditorId);
            var id = outfit.EditorId + (stem.Length > 0 && named.Add(stem) ? stem : (index + 1).ToString(CultureInfo.InvariantCulture));
            List<Entry> alternatives = [];
            foreach (var (alternative, k) in role.Alternatives.Select((a, k) => (a, k)))
            {
                if (alternative is [var piece])
                {
                    alternatives.Add(new Entry(piece, null));
                    continue;
                }
                var words = SetWords.Shared([.. alternative.Select(editorIds)], pieces: true, besides: id);
                var together = id + (words.Length > 0 ? words : (k + 1).ToString(CultureInfo.InvariantCulture));
                records.Add(new Record(together, "LeveledItem", [.. alternative.Select(p => new Entry(p, null))], UseAll: true));
                alternatives.Add(new Entry(null, together));
            }
            records.Add(new Record(id, "LeveledItem", alternatives, ChanceNone: role.ChanceNone));
            entries.Add(new Entry(null, id));
        }
        return entries;
    }
}
