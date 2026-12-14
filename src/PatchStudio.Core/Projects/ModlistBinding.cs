// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;

namespace PatchStudio.Core.Projects;

public static class ModlistBinding
{
    /// <summary>The library's modlist the identity names; the game is read only for those whose manager, profile and instance match.</summary>
    public static Modlist? Find(ModlistLibrary library, ModlistIdentity identity) =>
        library.Entries.Select(e => e.Modlist)
            .Where(m => identity.Names(m, identity.Release))
            .FirstOrDefault(m => m.Source.ReadGame() == identity.Release);
}
