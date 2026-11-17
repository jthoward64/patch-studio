// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Masters;

namespace PatchStudio.Core.GameSetup.LoadOrder;

internal static class PluginMasters
{
    /// <returns>The masters in the plugin's header, or null when it cannot be read.</returns>
    public static ModKey[]? Read(ModKey key, DataFile file, GameRelease release) =>
        Untrusted.Try(() => MasterReferenceCollection.FromPath(new ModPath(key, file.FullPath), release).Masters.Select(m => m.Master).ToArray());
}
