// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Discovery;

public static class ModlistCatalog
{
    /// <returns>Stored modlists first, then discovered ones not stored; a stored modlist is discovered when discovery found its id.</returns>
    public static IReadOnlyList<ModlistEntry> Merge(IReadOnlyList<Modlist> stored, IReadOnlyList<Modlist> discovered)
    {
        var found = discovered.Select(m => m.Id).ToHashSet();
        var kept = stored.Select(m => m.Id).ToHashSet();
        return
        [
            .. stored.Select(m => new ModlistEntry(m, found.Contains(m.Id))),
            .. discovered.Where(m => !kept.Contains(m.Id)).Select(m => new ModlistEntry(m, Discovered: true)),
        ];
    }

    /// <returns>Those worth storing: the user's own, and discovered ones the user renamed or excluded mods from.</returns>
    public static IReadOnlyList<Modlist> Storable(IEnumerable<Modlist> modlists, IReadOnlyList<Modlist> discovered)
    {
        var found = discovered.ToDictionary(m => m.Id);
        return [.. modlists.Where(m => !found.TryGetValue(m.Id, out var original) || original.Name != m.Name || m.ExcludedMods.Count > 0)];
    }
}
