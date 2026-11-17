// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Storage;

namespace PatchStudio.Core.Modlists.Discovery;

/// <summary>Every modlist the user can pick: those stored, and those found on this computer.</summary>
/// <param name="Stored">The user's stored modlists.</param>
/// <param name="Discovered">The modlists discovery found.</param>
public sealed record ModlistLibrary(StoredModlists Stored, IReadOnlyList<Modlist> Discovered)
{
    public IReadOnlyList<ModlistEntry> Entries { get; } = ModlistCatalog.Merge(Stored.Modlists, Discovered);

    /// <param name="storePath">The stored modlists' file.</param>
    public static ModlistLibrary Load(string storePath) => new(ModlistStore.Load(storePath), ModlistDiscovery.Find());

    /// <returns>The modlist, stored or discovered, or null when it no longer exists.</returns>
    public Modlist? Find(Guid id) => Entries.FirstOrDefault(e => e.Modlist.Id == id)?.Modlist;
}
