// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>Notes the plugin of each form a read names. Its numbers tell only the game's own forms from others.</summary>
/// <param name="game">The game's main file.</param>
internal sealed class PluginsNamed(ModKey game) : IFormNumbers
{
    public HashSet<ModKey> All { get; } = [];

    public HashSet<ModKey> Written { get; } = [];

    public HashSet<ModKey> Combined { get; } = [];

    public uint Of(FormKey key)
    {
        Written.Add(key.ModKey);
        return Read(key);
    }

    public uint Read(FormKey key)
    {
        if (key.IsNull)
        {
            return 0;
        }
        All.Add(key.ModKey);
        return key.ModKey == game ? key.ID : PrevisNumbers.Unnamed | key.ID;
    }

    public uint Reference(FormKey key, bool combinable)
    {
        if (combinable)
        {
            Combined.Add(key.ModKey);
        }
        return Read(key);
    }
}
