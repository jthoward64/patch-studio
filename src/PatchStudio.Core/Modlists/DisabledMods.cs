// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Archives;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists.Archives;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Modlists;

/// <summary>A modlist's disabled mods: their plugins and files, read beside the load order and never loaded.</summary>
public sealed class DisabledMods
{
    private static readonly ConditionalWeakTable<GameData, DisabledMods> Read = [];

    private readonly GameData _data;
    private readonly DataFileIndex _loose;
    private readonly ArchiveIndex _archives;
    private readonly Dictionary<ModKey, DataFile> _plugins;
    private readonly ConcurrentDictionary<RecordKind, Lazy<IReadOnlyDictionary<FormKey, IReadOnlyList<ModKey>>>> _having = new();

    private DisabledMods(GameData data)
    {
        _data = data;
        var release = data.Source.Release;
        var layers = data.Source.Disabled;
        _loose = DataFileIndex.Build(data.Source with { Layers = layers });
        var rank = layers.Select((l, i) => (l, i)).ToDictionary(p => p.l, p => p.i);
        var roots = _loose.Files.Where(f => !f.Path.Contains('/', StringComparison.Ordinal)).OrderBy(f => rank[f.Layer]).ToList();

        var loaded = data.LoadOrder.Plugins.Where(p => p.File is not null).Select(p => p.ModKey).ToHashSet();
        _plugins = [];
        foreach (var file in roots)
        {
            if (ModKey.TryFromFileName(file.Path, out var key) && !loaded.Contains(key))
            {
                _plugins[key] = file;
            }
        }
        Plugins = [.. _plugins.Keys];

        var extension = Archive.GetExtension(release);
        _archives = ArchiveIndex.Build([.. roots.Where(f => f.Path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))], a => ArchiveContents.List(release, a));
    }

    /// <summary>Disabled mods' plugins the load order does not have, lowest priority first; of two with one name, the higher mod's.</summary>
    public IReadOnlyList<ModKey> Plugins { get; }

    /// <summary>Those of the modlist, read once and kept while the modlist is.</summary>
    public static DisabledMods Of(GameData data) => Read.GetValue(data, d => new DisabledMods(d));

    /// <returns>Where a disabled plugin is; null for any other.</returns>
    public DataFile? File(ModKey plugin) => _plugins.TryGetValue(plugin, out var file) ? file : null;

    /// <returns>The disabled mod installing the plugin; null for any other.</returns>
    public string? ModOf(ModKey plugin) => File(plugin)?.Layer.Name;

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <returns>Every disabled mod's file at the path, archives first, each lowest priority first.</returns>
    public IReadOnlyList<GameFile> Providers(string path) =>
        [.. _archives.All(path).Select(a => new GameFile(a.Path, a)), .. _loose.All(path).Select(l => new GameFile(l.Path, l))];

    /// <returns>Each record of the kind the disabled plugins have, with those having it, lowest priority first.</returns>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<ModKey>> Having(RecordKind kind) =>
        _having.GetOrAdd(kind, k => new(() =>
        {
            var reader = new PluginReader(_data);
            var found = new ConcurrentDictionary<ModKey, IReadOnlyList<FormKey>>();
            Parallel.ForEach(Plugins, plugin =>
            {
                if (Untrusted.Try(() => reader.Open(plugin)) is { } mod)
                {
                    using (mod)
                    {
                        found[plugin] = Untrusted.Try(() => k.In(mod).Select(r => r.FormKey).ToList()) ?? [];
                    }
                }
            });
            var having = new Dictionary<FormKey, List<ModKey>>();
            foreach (var plugin in Plugins.Where(found.ContainsKey))
            {
                foreach (var key in found[plugin])
                {
                    (having.TryGetValue(key, out var list) ? list : having[key] = []).Add(plugin);
                }
            }
            return having.ToDictionary(h => h.Key, IReadOnlyList<ModKey> (h) => h.Value);
        })).Value;
}
