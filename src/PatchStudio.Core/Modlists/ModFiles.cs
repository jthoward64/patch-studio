// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists;

public static class ModFiles
{
    /// <summary>The mod's copy of a file, loose or in one of its archives, whether the mod is enabled or not; null when it has none.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="path">Relative to the data folder.</param>
    /// <param name="mod">The mod's name.</param>
    public static GameFile? Of(GameData data, string path, string mod)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.Providers(path).Concat(DisabledMods.Of(data).Providers(path)).LastOrDefault(f => string.Equals(f.Installed.Layer.Name, mod, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The copy of a file read for a mod: its own where it has one, else the one the game loads; null when there is neither.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="path">Relative to the data folder.</param>
    /// <param name="mod">The mod's name; null for the copy the game loads.</param>
    public static GameFile? Read(GameData data, string path, string? mod)
    {
        ArgumentNullException.ThrowIfNull(data);
        return (mod is null ? null : Of(data, path, mod)) ?? (data.TryGet(path, out var file) ? file : null);
    }
}
