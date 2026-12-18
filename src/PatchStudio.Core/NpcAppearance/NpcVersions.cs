// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.NpcAppearance;

internal static class NpcVersions
{
    /// <summary>Every version of each NPC more than one plugin has, in load order, kept for those an override changes the face of.</summary>
    /// <remarks>Each plugin is opened once per pass: the first versions, then the overrides, compared as they are read.</remarks>
    public static IReadOnlyDictionary<FormKey, IReadOnlyList<NpcVersion>> Read(RecordResolver records, INpcAppearance appearance)
    {
        var kind = records.Kind("Npc");
        var overridden = records.Catalog(kind).Records.Where(r => r.Overrides.Count > 1).ToList();
        var reader = new PluginReader(records.Data);
        var defaults = appearance.Fields.Where(f => f.On).ToList();

        var firsts = new ConcurrentDictionary<FormKey, NpcVersion>();
        Each(reader, kind, overridden.GroupBy(r => r.Overrides[0], r => r.FormKey), (plugin, record) =>
            firsts[record.FormKey] = new NpcVersion(plugin, appearance.Race(record), appearance.FaceTemplate(record), RecordCopy.WithoutChildren(record), []));

        var later = new ConcurrentDictionary<(FormKey Npc, ModKey Plugin), NpcVersion>();
        Each(reader, kind, overridden.SelectMany(r => r.Overrides.Skip(1).Select(p => (Plugin: p, r.FormKey))).GroupBy(o => o.Plugin, o => o.FormKey), (plugin, record) =>
        {
            if (firsts.TryGetValue(record.FormKey, out var first))
            {
                var differing = FieldCopy.Differing(first.Face!, record).ToHashSet(StringComparer.Ordinal);
                List<string> changes = [.. defaults.Where(f => f.Differs(differing, first.Face!, record)).Select(f => f.Name)];
                var face = changes.Count > 0 ? RecordCopy.WithoutChildren(record) : null;
                later[(record.FormKey, plugin)] = new NpcVersion(plugin, appearance.Race(record), appearance.FaceTemplate(record), face, changes);
            }
        });

        return overridden
            .Where(r => firsts.ContainsKey(r.FormKey) && r.Overrides.Skip(1).Any(p => later.GetValueOrDefault((r.FormKey, p))?.Face is not null))
            .ToDictionary(
                r => r.FormKey,
                IReadOnlyList<NpcVersion> (r) => [firsts[r.FormKey], .. r.Overrides.Skip(1).Select(p => later.GetValueOrDefault((r.FormKey, p))).OfType<NpcVersion>()]);
    }

    // each plugin's versions of the NPCs named for it; a plugin that cannot be opened is left out, as its catalog already reports
    private static void Each(PluginReader reader, RecordKind kind, IEnumerable<IGrouping<ModKey, FormKey>> byPlugin, Action<ModKey, IMajorRecordGetter> read) =>
        Parallel.ForEach(byPlugin, group =>
        {
            var wanted = group.ToHashSet();
            if (Untrusted.Try(() => reader.Open(group.Key)) is not { } mod)
            {
                return;
            }
            using (mod)
            {
                foreach (var record in kind.In(mod).Where(r => wanted.Contains(r.FormKey)))
                {
                    read(group.Key, record);
                }
            }
        });
}
