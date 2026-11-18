// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Order;
using Mutagen.Bethesda.Plugins.Order.DI;

namespace PatchStudio.Core.Modlists.LoadOrder;

/// <summary>The listed load order, as Mutagen orders it, with presence checked against the data view rather than a real folder.</summary>
internal static class LoadOrderListings
{
    /// <returns>
    /// Implicit masters, then Creation Club plugins from the game's <c>.ccc</c>, then <c>plugins.txt</c>; and the official ones, the implicit
    /// masters and the Creation Club plugins.
    /// </returns>
    public static (ILoadOrderListingGetter[] Listings, IReadOnlySet<ModKey> Official) Read(DataSource source, Func<ModKey, bool> present)
    {
        LoadOrderListing[] implicits =
            [.. Implicits.Get(source.Release).Listings.Where(present).Select(k => new LoadOrderListing(k, enabled: true))];
        var implicitKeys = implicits.Select(l => l.ModKey).ToHashSet();
        var listed = File.Exists(source.PluginsFile)
            ? PluginListings.RawLoadOrderListingsFromPath(source.PluginsFile, source.Release).Where(l => !implicitKeys.Contains(l.ModKey)).ToArray()
            : [];
        var creationClub = CreationClub(source, present);
        return ([.. new OrderListings().Order(implicits, listed, creationClub, l => l.ModKey)], implicitKeys.Concat(creationClub.Select(l => l.ModKey)).ToHashSet());
    }

    private static ILoadOrderListingGetter[] CreationClub(DataSource source, Func<ModKey, bool> present)
    {
        var path = Path.Combine(source.GameDirectory, $"{source.Release.ToCategory()}.ccc");
        if (!File.Exists(path))
        {
            return [];
        }
        using var stream = File.OpenRead(path);
        return [.. new CreationClubRawListingsReader().Read(stream).Where(l => present(l.ModKey))];
    }
}
