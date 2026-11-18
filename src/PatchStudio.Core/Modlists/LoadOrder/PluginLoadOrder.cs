// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Modlists.LoadOrder;

/// <summary>The plugins a modlist loads, in order.</summary>
public sealed class PluginLoadOrder
{
    private PluginLoadOrder(IReadOnlyList<Plugin> plugins, IReadOnlySet<ModKey> official) => (Plugins, Official) = (plugins, official);

    /// <summary>Every listed plugin in load order, enabled or not.</summary>
    public IReadOnlyList<Plugin> Plugins { get; }

    public IEnumerable<Plugin> Active => Plugins.Where(p => p.Active);

    /// <summary>The game's own plugins that are present: its implicit masters and the Creation Club plugins its <c>.ccc</c> lists.</summary>
    public IReadOnlySet<ModKey> Official { get; }

    /// <summary>Enabled plugins that cannot load.</summary>
    public IEnumerable<Plugin> Dropped => Plugins.Where(p => p.Enabled && p.Problem is not null);

    /// <summary>Implicit masters, then Creation Club plugins, then <c>plugins.txt</c>; each plugin needs its masters active above it.</summary>
    public static PluginLoadOrder Build(DataSource source, DataFileIndex index)
    {
        var (listings, official) = LoadOrderListings.Read(source, key => index.TryGet(key.FileName, out _));
        var files = new DataFile?[listings.Length];
        var masters = new IReadOnlyList<ModKey>?[listings.Length];
        Parallel.For(0, listings.Length, i =>
        {
            if (index.TryGet(listings[i].ModKey.FileName, out var file))
            {
                files[i] = file;
                masters[i] = PluginMasters.Read(listings[i].ModKey, file, source.Release);
            }
        });

        var active = new HashSet<ModKey>();
        var plugins = new List<Plugin>(listings.Length);
        for (var i = 0; i < listings.Length; i++)
        {
            var (problem, master) = Problem(files[i], masters[i], active);
            var plugin = new Plugin(listings[i].ModKey, listings[i].Enabled, files[i], masters[i] ?? [], problem, master);
            if (plugin.Active)
            {
                active.Add(plugin.ModKey);
            }
            plugins.Add(plugin);
        }
        return new PluginLoadOrder(plugins, official);
    }

    private static (PluginProblem? Problem, ModKey? Master) Problem(DataFile? file, IReadOnlyList<ModKey>? masters, HashSet<ModKey> active) =>
        (file, masters) switch
        {
            (null, _) => (PluginProblem.Missing, null),
            (_, null) => (PluginProblem.Unreadable, null),
            (_, var list) when list.FirstOrDefault(m => !active.Contains(m)) is { IsNull: false } missing => (PluginProblem.MasterNotLoaded, missing),
            _ => (null, null),
        };
}
