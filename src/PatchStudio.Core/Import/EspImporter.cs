// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Exceptions;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Import;

/// <param name="Actions">A manual Edit per change the plugin makes that an Edit kind covers.</param>
/// <param name="Carried">What it found but could not bring in, such as changes no Edit covers, kept as written and not editable.</param>
/// <param name="Unreadable">The records it overrides that Mutagen cannot read in full, left out.</param>
public sealed record ImportResult(IReadOnlyList<ProjectAction> Actions, IReadOnlyList<Contract.Problem> Carried, IReadOnlyList<UnreadableRecord> Unreadable)
{
    /// <summary>The plugin's versions of the records whose fields no Edit covers, which the actions' carried Edits copy those fields from.</summary>
    public IReadOnlyList<IMajorRecordGetter> Stored { get; init; } = [];
}

public static class EspImporter
{
    /// <summary>Diffs each record the plugin overrides against the version before it in the load order.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="plugin">An active plugin.</param>
    public static ImportResult Import(RecordResolver records, ModKey plugin)
    {
        var reader = new PluginReader(records.Data);
        var fields = RecordReaders.For(records.Data.Source.Release);
        var mutator = RecordMutators.For(records.Data.Source.Release);
        var actions = new List<ProjectAction>();
        var carried = new Dictionary<(string? RecordType, CarriedChange Change), int>();
        var unreadable = new List<UnreadableRecord>();
        var stored = new List<IMajorRecordGetter>();
        void Carry(string? recordType, CarriedChange change) => carried[(recordType, change)] = carried.GetValueOrDefault((recordType, change)) + 1;

        using var mod = reader.Open(plugin);
        var overrides = new List<(RecordKind Kind, IMajorRecordGetter After, ModKey Before)>();
        foreach (var kind in records.Kinds)
        {
            var mine = new List<IMajorRecordGetter>();
            foreach (var record in kind.In(mod))
            {
                try
                {
                    mine.Add(record.DeepCopy());
                }
                catch (RecordException)
                {
                    unreadable.Add(new UnreadableRecord(record.FormKey, record.EditorID));
                }
            }
            if (mine.Count == 0)
            {
                continue;
            }
            var chains = records.Catalog(kind).Records.ToDictionary(r => r.FormKey, r => r.Overrides);
            foreach (var record in mine)
            {
                var chain = chains.GetValueOrDefault(record.FormKey) ?? [];
                var at = chain.ToList().IndexOf(plugin);
                var before = at > 0 ? chain[at - 1] : (ModKey?)null;
                if (record.FormKey.ModKey == plugin || before is not { } earlier)
                {
                    Carry(null, new CarriedChange(CarriedKind.NewRecords));
                    continue;
                }
                overrides.Add((kind, record, earlier));
            }
        }

        // open each earlier plugin once
        foreach (var group in overrides.GroupBy(o => o.Before))
        {
            using var earlier = reader.Open(group.Key);
            foreach (var kindGroup in group.GroupBy(o => o.Kind))
            {
                var wanted = kindGroup.ToDictionary(o => o.After.FormKey, o => o.After);
                foreach (var before in kindGroup.Key.In(earlier).Where(r => wanted.ContainsKey(r.FormKey)))
                {
                    IReadOnlyList<Edit> edits;
                    IReadOnlyList<CarriedChange> notCovered;
                    try
                    {
                        edits = RecordDiff.Of(before, wanted[before.FormKey], fields, mutator, out notCovered);
                    }
                    catch (RecordException)
                    {
                        unreadable.Add(new UnreadableRecord(before.FormKey, before.EditorID));
                        continue;
                    }
                    actions.AddRange(edits.Select(e => new AddRule(e)));
                    var uncovered = notCovered.Where(c => c.Kind == CarriedKind.Field && c.Field is not null).Select(c => c.Field!).ToList();
                    if (uncovered.Count > 0)
                    {
                        actions.Add(new AddRule(new Contract.Rules.Rule(new Contract.Rules.FormIs(before.FormKey), [.. uncovered.Select(f => new CarryField("", f))])));
                        stored.Add(wanted[before.FormKey]);
                    }
                    foreach (var field in notCovered.Where(c => c.Kind != CarriedKind.Field))
                    {
                        Carry(kindGroup.Key.Name, field);
                    }
                }
            }
        }
        return new ImportResult(actions,
        [
            .. carried.OrderBy(c => c.Key.RecordType, StringComparer.Ordinal).ThenBy(c => c.Key.Change.Kind).ThenBy(c => c.Key.Change.Field, StringComparer.Ordinal)
                .Select(c => new Carried(c.Key.RecordType, c.Key.Change, c.Value)),
        ], unreadable)
        {
            Stored = stored,
        };
    }
}
