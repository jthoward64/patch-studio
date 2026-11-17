// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Masters;
using Mutagen.Bethesda.Plugins.Order;
using Mutagen.Bethesda.Plugins.Order.DI;

namespace PatchStudio.Core.GameSetup;

public enum PluginProblem
{
    /// <summary>No layer provides the plugin.</summary>
    Missing,

    /// <summary>The header could not be read.</summary>
    Unreadable,

    /// <summary>A master is not active earlier in the load order.</summary>
    MasterNotLoaded,
}

/// <summary>A plugin in the load order.</summary>
/// <param name="ModKey">The plugin's name.</param>
/// <param name="Enabled">Whether the load order enables it.</param>
/// <param name="File">Where it comes from, when present.</param>
/// <param name="Masters">Its masters, empty when it could not be read.</param>
/// <param name="Problem">Why it cannot load, if it cannot.</param>
/// <param name="Master">The master that is not loaded, for <see cref="PluginProblem.MasterNotLoaded"/>.</param>
public sealed record Plugin(ModKey ModKey, bool Enabled, DataFile? File, IReadOnlyList<ModKey> Masters, PluginProblem? Problem, ModKey? Master)
{
    public bool Active => Enabled && Problem is null;
}

/// <summary>The plugins a game setup loads, in order.</summary>
public sealed class PluginLoadOrder
{
    private PluginLoadOrder(IReadOnlyList<Plugin> plugins) => Plugins = plugins;

    /// <summary>Every listed plugin in load order, enabled or not.</summary>
    public IReadOnlyList<Plugin> Plugins { get; }

    public IEnumerable<Plugin> Active => Plugins.Where(p => p.Active);

    /// <summary>Enabled plugins that cannot load.</summary>
    public IEnumerable<Plugin> Dropped => Plugins.Where(p => p.Enabled && p.Problem is not null);

    /// <summary>Implicit masters, then Creation Club plugins from the game's <c>.ccc</c>, then <c>plugins.txt</c>.</summary>
    public static PluginLoadOrder Build(GameRelease release, DataSource source, DataFileIndex index)
    {
        bool Present(ModKey key) => index.TryGet(key.FileName, out _);

        LoadOrderListing[] implicits = [.. Implicits.Get(release).Listings.Where(Present).Select(k => new LoadOrderListing(k, enabled: true))];
        var implicitKeys = implicits.Select(l => l.ModKey).ToHashSet();
        var listed = File.Exists(source.PluginsFile)
            ? PluginListings.RawLoadOrderListingsFromPath(source.PluginsFile, release).Where(l => !implicitKeys.Contains(l.ModKey)).ToArray()
            : [];
        var ordered = new OrderListings().Order(implicits, listed, CreationClub(release, source, Present), l => l.ModKey).ToArray();

        var files = new DataFile?[ordered.Length];
        var masters = new IReadOnlyList<ModKey>?[ordered.Length];
        Parallel.For(0, ordered.Length, i =>
        {
            if (index.TryGet(ordered[i].ModKey.FileName, out var file))
            {
                files[i] = file;
                masters[i] = ReadMasters(ordered[i].ModKey, file, release);
            }
        });

        var active = new HashSet<ModKey>();
        var plugins = new List<Plugin>(ordered.Length);
        for (var i = 0; i < ordered.Length; i++)
        {
            var (problem, master) = (files[i], masters[i]) switch
            {
                (null, _) => (PluginProblem.Missing, null),
                (_, null) => (PluginProblem.Unreadable, null),
                (_, var list) when list.FirstOrDefault(m => !active.Contains(m)) is { IsNull: false } missing =>
                    (PluginProblem.MasterNotLoaded, missing),
                _ => ((PluginProblem?)null, (ModKey?)null),
            };
            var plugin = new Plugin(ordered[i].ModKey, ordered[i].Enabled, files[i], masters[i] ?? [], problem, master);
            if (plugin.Active)
            {
                active.Add(plugin.ModKey);
            }
            plugins.Add(plugin);
        }
        return new PluginLoadOrder(plugins);
    }

    private static ILoadOrderListingGetter[] CreationClub(GameRelease release, DataSource source, Func<ModKey, bool> present)
    {
        var path = Path.Combine(source.GameDirectory, $"{release.ToCategory()}.ccc");
        if (!File.Exists(path))
        {
            return [];
        }
        using var stream = File.OpenRead(path);
        return [.. new CreationClubRawListingsReader().Read(stream).Where(l => present(l.ModKey))];
    }

    [SuppressMessage("Design", "CA1031", Justification = "A plugin file can be malformed in any way; the plugin is reported as unreadable")]
    private static ModKey[]? ReadMasters(ModKey key, DataFile file, GameRelease release)
    {
        try
        {
            return [.. MasterReferenceCollection.FromPath(new ModPath(key, file.FullPath), release).Masters.Select(m => m.Master)];
        }
        catch (Exception)
        {
            return null;
        }
    }
}
