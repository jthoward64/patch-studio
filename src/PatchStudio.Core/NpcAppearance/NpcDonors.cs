// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>The faces any NPC can take from another.</summary>
public static class NpcDonors
{
    /// <summary>Every plugin's version of every NPC that has a face of its own rather than its template's, in enabled and disabled plugins alike.</summary>
    /// <param name="records">The modlist's records.</param>
    public static IReadOnlyList<NpcDonor> Read(RecordResolver records)
    {
        var kind = records.Kind("Npc");
        var appearance = KnownGames.For(records.Data.Source.Release).NpcAppearance;
        var mods = new PluginMods(records.Data);
        var off = mods.Disabled.Having(kind);
        IEnumerable<(ModKey, RecordKind, FormKey)> wanted =
        [
            .. records.Catalog(kind).Records.SelectMany(r => r.Overrides.Select(p => (p, kind, r.FormKey))),
            .. off.SelectMany(o => o.Value.Select(p => (p, kind, o.Key))),
        ];
        var found = new ConcurrentBag<NpcDonor>();
        PluginVersions.Each(new PluginReader(records.Data), wanted, (plugin, record) =>
        {
            if (appearance.FaceTemplate(record) is null)
            {
                var mod = mods.Of(plugin);
                var (source, faceGenMod) = FaceGenOf(records.Data, appearance, record.FormKey, mod);
                found.Add(new NpcDonor(record.FormKey, plugin, mod, record.EditorID, RecordNames.Read(record), appearance.Race(record), mods.Off(plugin), source, faceGenMod));
            }
        });
        return [.. found.OrderBy(d => d.Npc.ToString(), StringComparer.Ordinal).ThenBy(d => d.Plugin.FileName.String, StringComparer.OrdinalIgnoreCase)];
    }

    /// <returns>The FaceGen going with an NPC's face from a mod: the mod's own, enabled or not, or else the load order's.</returns>
    internal static (FaceGenSource Source, string? Mod) FaceGenOf(Modlists.GameData data, INpcAppearance appearance, FormKey npc, string mod)
    {
        var path = appearance.FaceGenFiles(npc)[0];
        return ModFiles.Of(data, path, mod) is not null ? (FaceGenSource.Own, mod)
            : data.Providers(path) is [.., var pack] ? (FaceGenSource.Pack, pack.Installed.Layer.Name)
            : (FaceGenSource.None, null);
    }
}
