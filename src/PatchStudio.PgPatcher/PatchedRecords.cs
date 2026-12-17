// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Tools;

namespace PatchStudio.PgPatcher;

/// <summary>Takes the plugins PGPatcher wrote in as a layer's records.</summary>
internal static class PatchedRecords
{
    /// <param name="session">The project.</param>
    /// <param name="layer">The layer that ran.</param>
    /// <param name="plugins">The plugins it wrote, each by its name and where it is.</param>
    /// <param name="shown">The records it was shown of the load order.</param>
    /// <param name="below">The records of the layers below, which it read over the load order's.</param>
    /// <returns>What it changed of the records as it found them, and the texture sets it made as the project's own.</returns>
    public static ToolRecords Of(ProjectSession session, string layer, IReadOnlyList<(string Name, string Real)> plugins, RecordResolver shown, PluginBelow below)
    {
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
        var held = below.Plugin.EnumerateMajorRecords().ToDictionary(r => r.FormKey, r => r);
        var allocator = StableAllocator.For(
            session.Project, release, layer, held.Keys.Where(k => k.ModKey == ProjectRecords.Plugin).Select(k => k.ID));
        var made = written.Values.Where(r => own.Contains(r.FormKey.ModKey)).OrderBy(r => r.FormKey.ModKey.FileName.String, StringComparer.Ordinal).ThenBy(r => r.FormKey.ID)
            .ToDictionary(r => r.FormKey, r => allocator.GetNextFormKey(r.EditorID));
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
                taken.RemapLinks(made);
                content.Add(taken, null);
            }
            else if ((held.GetValueOrDefault(form) ?? found.GetValueOrDefault(form)?.Record) is { } before)
            {
                record.RemapLinks(made);
                content.Add(record, before);
            }
        }
        return new ToolRecords(content.Actions, content.Stored);
    }
}
