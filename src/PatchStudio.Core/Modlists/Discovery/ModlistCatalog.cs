// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Storage;

namespace PatchStudio.Core.Modlists.Discovery;

public static class ModlistCatalog
{
    /// <returns>Stored modlists first, then discovered ones not stored, with their stars; a stored modlist is discovered when discovery found its id.</returns>
    public static IReadOnlyList<ModlistEntry> Merge(StoredModlists stored, IReadOnlyList<Modlist> discovered)
    {
        var found = discovered.Select(m => m.Id).ToHashSet();
        var kept = stored.Modlists.Select(m => m.Id).ToHashSet();
        var starred = stored.StarredDiscovered.ToHashSet();
        return
        [
            .. stored.Modlists.Select(m => new ModlistEntry(m, found.Contains(m.Id))),
            .. discovered.Where(m => !kept.Contains(m.Id)).Select(m => new ModlistEntry(m with { Starred = starred.Contains(m.Id) }, Discovered: true)),
        ];
    }

    /// <returns>
    /// Those worth storing: the user's own, and discovered ones the user renamed or excluded mods from; of the rest, the
    /// starred ones by id.
    /// </returns>
    public static StoredModlists Storable(IEnumerable<Modlist> modlists, IReadOnlyList<Modlist> discovered)
    {
        var found = discovered.ToDictionary(m => m.Id);
        var all = modlists.ToList();
        bool Rediscoverable(Modlist m) => found.TryGetValue(m.Id, out var original) && original.Name == m.Name && m.ExcludedMods.Count == 0;
        return new StoredModlists(
            [.. all.Where(m => !Rediscoverable(m))],
            [.. all.Where(m => Rediscoverable(m) && m.Starred).Select(m => m.Id)],
            ReadOnly: false);
    }
}
