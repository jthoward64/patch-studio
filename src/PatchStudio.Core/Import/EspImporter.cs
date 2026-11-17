// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Import;

/// <param name="Actions">A manual Edit per change the plugin makes that an Edit kind covers.</param>
/// <param name="Carried">What the plugin changes that no Edit covers, with how many records, kept as written and not editable.</param>
public sealed record ImportResult(IReadOnlyList<ProjectAction> Actions, IReadOnlyList<string> Carried);

public static class EspImporter
{
    /// <summary>Diffs each record the plugin overrides against the version before it in the load order.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="plugin">An active plugin, or the name of the plugin in <paramref name="file"/>.</param>
    /// <param name="file">A plugin outside the load order; its records are diffed against the load order's winners, or
    /// against the version before the plugin of the same name when that plugin is active.</param>
    public static ImportResult Import(RecordResolver records, ModKey plugin, string? file = null)
    {
        var reader = new PluginReader(records.Data);
        var fields = RecordReaders.For(records.Data.Source.Release);
        var actions = new List<ProjectAction>();
        var carried = new Dictionary<string, int>(StringComparer.Ordinal);
        void Carry(string what) => carried[what] = carried.GetValueOrDefault(what) + 1;

        using var mod = file is null ? reader.Open(plugin) : reader.OpenFile(file);
        var overrides = new List<(RecordKind Kind, IMajorRecordGetter After, ModKey Before)>();
        foreach (var kind in records.Kinds)
        {
            var mine = mod.EnumerateMajorRecords(kind.Getter).Select(r => r.DeepCopy()).ToList();
            if (mine.Count == 0)
            {
                continue;
            }
            var chains = records.Catalog(kind).Records.ToDictionary(r => r.FormKey, r => r.Overrides);
            foreach (var record in mine)
            {
                var chain = chains.GetValueOrDefault(record.FormKey) ?? [];
                var at = chain.ToList().IndexOf(plugin);
                var before = at > 0 ? chain[at - 1] : at < 0 && chain.Count > 0 ? chain[^1] : (ModKey?)null;
                if (record.FormKey.ModKey == plugin || before is not { } earlier)
                {
                    Carry("new records");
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
                foreach (var before in earlier.EnumerateMajorRecords(kindGroup.Key.Getter).Where(r => wanted.ContainsKey(r.FormKey)))
                {
                    var edits = RecordDiff.Of(before, wanted[before.FormKey], fields, out var notCovered);
                    actions.AddRange(edits.Select(e => new AddManualEdit(e)));
                    foreach (var field in notCovered)
                    {
                        Carry($"{kindGroup.Key.Name} {field}");
                    }
                }
            }
        }
        return new ImportResult(actions, [.. carried.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key}: {c.Value} records")]);
    }

    /// <summary>Converts a Spriggit folder to a plugin with the user's Spriggit CLI, then imports it.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="folder">Spriggit's text for one plugin, in a folder named after the plugin.</param>
    /// <param name="spriggit">The CLI.</param>
    /// <exception cref="InvalidOperationException">Spriggit failed.</exception>
    public static ImportResult ImportSpriggit(RecordResolver records, string folder, SpriggitCli spriggit)
    {
        var plugin = ModKey.FromFileName(Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)));
        var staging = Directory.CreateTempSubdirectory("patchstudio-spriggit-").FullName;
        try
        {
            var file = Path.Combine(staging, plugin.FileName);
            if (spriggit.Deserialize(folder, file) is { } failed)
            {
                throw new InvalidOperationException(failed);
            }
            return Import(records, plugin, file);
        }
        finally
        {
            Directory.Delete(staging, recursive: true);
        }
    }
}
