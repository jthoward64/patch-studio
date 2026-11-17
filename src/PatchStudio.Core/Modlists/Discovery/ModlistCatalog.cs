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
}
