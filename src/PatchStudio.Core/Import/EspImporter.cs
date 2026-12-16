// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Exceptions;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Import;

/// <param name="Actions">A manual Edit per change the plugin makes that an Edit kind covers, and the records it creates.</param>
/// <param name="Carried">What it found but could not bring in, such as changes no Edit covers, kept as written and not editable.</param>
/// <param name="Unreadable">The records it makes that Mutagen cannot read in full, left out.</param>
public sealed record ImportResult(IReadOnlyList<ProjectAction> Actions, IReadOnlyList<Contract.Problem> Carried, IReadOnlyList<UnreadableRecord> Unreadable)
{
    /// <summary>The plugin's versions of the records whose fields no Edit covers, which the actions' carried Edits copy those fields from.</summary>
    public IReadOnlyList<IMajorRecordGetter> Stored { get; init; } = [];

    /// <summary>The data paths of the files the import read.</summary>
    public IReadOnlyList<string> Files { get; init; } = [];
}

public static class EspImporter
{
    /// <summary>Diffs each record the plugin overrides against the version before it in the load order, and brings in the records it creates at IDs
    /// free in the project with every reference to them following.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="plugin">An active plugin.</param>
    /// <param name="project">The project the created records take free IDs in.</param>
    public static ImportResult Import(RecordResolver records, ModKey plugin, Project project)
    {
        var reader = new PluginReader(records.Data);
        var content = new PluginContent(records.Data.Source.Release);
        var allocator = StableAllocator.For(project, records.Data.Source.Release);
        var unreadable = new List<UnreadableRecord>();

        using var mod = reader.Open(plugin);
        var created = new List<IMajorRecord>();
        var overrides = new List<(RecordKind Kind, IMajorRecord After, ModKey Before)>();
        foreach (var kind in records.Kinds)
        {
            var mine = new List<IMajorRecord>();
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
                if (record.FormKey.ModKey == plugin || at <= 0)
                {
                    created.Add(record);
                    continue;
                }
                overrides.Add((kind, record, chain[at - 1]));
            }
        }

        var forms = created.ToDictionary(r => r.FormKey, r => allocator.GetNextFormKey(r.EditorID));
        foreach (var record in created)
        {
            var made = record.Duplicate(forms[record.FormKey]);
            made.RemapLinks(forms);
            content.Add(made, null);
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
                    var after = wanted[before.FormKey];
                    after.RemapLinks(forms);
                    try
                    {
                        content.Add(after, before);
                    }
                    catch (RecordException)
                    {
                        unreadable.Add(new UnreadableRecord(before.FormKey, before.EditorID));
                    }
                }
            }
        }
        return new ImportResult(content.Actions,
        [
            .. content.Uncovered.CountBy(c => c).OrderBy(c => c.Key.RecordType, StringComparer.Ordinal).ThenBy(c => c.Key.Change.Kind).ThenBy(c => c.Key.Change.Field, StringComparer.Ordinal)
                .Select(c => new Carried(c.Key.RecordType, c.Key.Change, c.Value)),
        ], unreadable)
        {
            Stored = content.Stored,
            Files = [plugin.FileName.String],
        };
    }
}
