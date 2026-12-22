// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>Notes the plugin of each form a read names; its numbers mean nothing.</summary>
internal sealed class PluginsNamed : IFormNumbers
{
    public HashSet<ModKey> Plugins { get; } = [];

    public uint Of(FormKey key)
    {
        Plugins.Add(key.ModKey);
        return key.ID;
    }
}
