// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.Tools;

/// <summary>Takes plugins a program wrote in as a layer's records.</summary>
public static class PluginRecords
{
    /// <param name="session">The project.</param>
    /// <param name="layer">The layer that ran.</param>
    /// <param name="plugins">The plugins it wrote, each by its name and where it is; a record in several is as the first has it.</param>
    /// <param name="shown">The records it was shown of the load order.</param>
    /// <param name="below">The records of the layers below, which it read over the load order's.</param>
    /// <param name="start">What it started from of the project's records, when that is not only <paramref name="below"/>.</param>
    /// <returns>What it changed of the records as it found them, and the texture sets it made as the project's own.</returns>
    public static ToolRecords Of(ProjectSession session, string layer, IReadOnlyList<(string Name, string Real)> plugins, RecordResolver shown, PluginBelow below, PluginBelow? start = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(plugins);
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(below);
        if (plugins.Count == 0)
        {
            return ToolRecords.None;
        }
        var release = session.Records.Data.Source.Release;
        var own = plugins.Select(p => ModKey.FromFileName(p.Name)).ToHashSet();
        var written = new Dictionary<FormKey, IMajorRecord>();
        foreach (var (name, real) in plugins)
        {
            using var plugin = ModFactory.ImportGetter(new ModPath(ModKey.FromFileName(name), real), release);
            foreach (var record in plugin.EnumerateMajorRecords())
            {
                written.TryAdd(record.FormKey, record.DeepCopy());
            }
        }
        var defined = (start ?? below).Defined;
        foreach (var keyword in defined.Keys)
        {
            written.Remove(keyword);
        }
        var held = below.Plugin.EnumerateMajorRecords().ToDictionary(r => r.FormKey, r => r);
        var allocator = StableAllocator.For(
            session.Project, release, layer, held.Keys.Where(k => k.ModKey == ProjectRecords.Plugin).Select(k => k.ID));
        var had = session.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Created.Select(c => c.Record).ToHashSet() ?? [];
        var made = written.Values.Where(r => own.Contains(r.FormKey.ModKey) && !held.ContainsKey(r.FormKey)).OrderBy(r => r.FormKey.ModKey.FileName.String, StringComparer.Ordinal).ThenBy(r => r.FormKey.ID)
            .ToDictionary(r => r.FormKey, r => had.Contains(r.FormKey) ? r.FormKey : allocator.GetNextFormKey(r.EditorID));
        // one keyword can have another FormKey in each of the two
        var keywords = below.Defined.ToDictionary(d => d.Value, d => d.Key, StringComparer.Ordinal);
        var links = made.Concat(defined.Where(d => keywords.GetValueOrDefault(d.Value, d.Key) != d.Key).Select(d => KeyValuePair.Create(d.Key, keywords[d.Value]))).ToDictionary();
        var changed = written.Keys.Where(k => !made.ContainsKey(k) && !held.ContainsKey(k)).ToList();
        var kinds = changed.Select(k => written[k].Registration.ClassType.Name).Distinct().Select(shown.FindKind).OfType<RecordKind>();
        var found = shown.Resolve(changed, kinds);
        var content = new PluginContent(release);
        foreach (var (form, record) in written)
        {
            if (made.TryGetValue(form, out var key))
            {
                var taken = record.Duplicate(key);
                taken.EditorID = record.EditorID;
                taken.RemapLinks(links);
                content.Add(taken, null);
            }
            else if ((held.GetValueOrDefault(form) ?? found.GetValueOrDefault(form)?.Record) is { } before)
            {
                record.RemapLinks(links);
                content.Add(record, before);
            }
        }
        var named = new Dictionary<FormKey, string>(defined);
        foreach (var (keyword, editorId) in below.Defined)
        {
            named[keyword] = editorId;
        }
        return new ToolRecords([.. content.Actions.Select(a => DefinedKeywords.Named(a, named))], content.Stored);
    }
}
