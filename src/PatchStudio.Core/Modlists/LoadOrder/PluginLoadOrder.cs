// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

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
    public static PluginLoadOrder Build(DataSource source, DataFileIndex index) => Build(source, index, null);

    /// <summary>The load order of another source, each plugin's masters read only where this order had not read its file.</summary>
    /// <param name="other">The source.</param>
    /// <param name="index">Its files.</param>
    /// <param name="changed">Where the files are that changed since this order read them; null for none.</param>
    public PluginLoadOrder For(DataSource other, DataFileIndex index, IReadOnlySet<string>? changed = null)
    {
        Dictionary<string, IReadOnlyList<ModKey>?> read = [with(StringComparer.Ordinal)];
        foreach (var plugin in Plugins.Where(p => p.File is { } file && changed?.Contains(file.FullPath) is not true))
        {
            read[plugin.File!.Value.FullPath] = plugin.Problem == PluginProblem.Unreadable ? null : plugin.Masters;
        }
        return Build(other, index, read);
    }

    // read: masters already read, by the plugin file's full path; null for one that did not read
    private static PluginLoadOrder Build(DataSource source, DataFileIndex index, Dictionary<string, IReadOnlyList<ModKey>?>? read)
    {
        var (listings, official) = LoadOrderListings.Read(source, key => index.TryGet(key.FileName, out _));
        var files = new DataFile?[listings.Length];
        var masters = new IReadOnlyList<ModKey>?[listings.Length];
        Parallel.For(0, listings.Length, i =>
        {
            if (index.TryGet(listings[i].ModKey.FileName, out var file))
            {
                files[i] = file;
                masters[i] = read is not null && read.TryGetValue(file.FullPath, out var known) ? known : PluginMasters.Read(listings[i].ModKey, file, source.Release);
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
