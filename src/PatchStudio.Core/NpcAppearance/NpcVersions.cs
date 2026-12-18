// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.NpcAppearance;

internal static class NpcVersions
{
    /// <summary>Every version of each NPC more than one plugin has, in load order then disabled mods' plugins, kept for those an override changes the face of.</summary>
    /// <remarks>Each plugin is opened once per pass: the first versions, then the overrides, compared as they are read.</remarks>
    public static IReadOnlyDictionary<FormKey, IReadOnlyList<NpcVersion>> Read(RecordResolver records, INpcAppearance appearance)
    {
        var kind = records.Kind("Npc");
        var disabled = DisabledMods.Of(records.Data).Having(kind);
        var overridden = records.Catalog(kind).Records
            .Select(r => (r.FormKey, Overrides: (IReadOnlyList<ModKey>)[.. r.Overrides, .. disabled.GetValueOrDefault(r.FormKey) ?? []]))
            .Where(r => r.Overrides.Count > 1)
            .ToList();
        var reader = new PluginReader(records.Data);
        var defaults = appearance.Fields.Where(f => f.On).ToList();

        var firsts = new ConcurrentDictionary<FormKey, NpcVersion>();
        PluginVersions.Each(reader, overridden.Select(r => (r.Overrides[0], kind, r.FormKey)), (plugin, record) =>
            firsts[record.FormKey] = new NpcVersion(plugin, appearance.Race(record), appearance.FaceTemplate(record), RecordCopy.WithoutChildren(record), []));

        var later = new ConcurrentDictionary<(FormKey Npc, ModKey Plugin), NpcVersion>();
        PluginVersions.Each(reader, overridden.SelectMany(r => r.Overrides.Skip(1).Select(p => (p, kind, r.FormKey))), (plugin, record) =>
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
}
