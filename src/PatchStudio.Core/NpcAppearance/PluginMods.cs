// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>The mod installing each plugin, enabled or disabled.</summary>
internal sealed class PluginMods(GameData data)
{
    private readonly Dictionary<ModKey, DataLayer> _layers = data.LoadOrder.Plugins.Where(p => p.File is not null).ToDictionary(p => p.ModKey, p => p.File!.Value.Layer);

    public DisabledMods Disabled { get; } = DisabledMods.Of(data);

    /// <summary>The mod's name; the game's own data folder by its folder name, a plugin no mod installs by its file name.</summary>
    public string Of(ModKey plugin) => _layers.GetValueOrDefault(plugin)?.Name ?? Disabled.ModOf(plugin) ?? plugin.FileName;

    /// <summary>Whether the plugin's mod is disabled, so the plugin never loads.</summary>
    public bool Off(ModKey plugin) => Disabled.File(plugin) is not null;

    /// <summary>Whether an enabled mod, rather than the game's own data, installs the plugin.</summary>
    public bool InMod(ModKey plugin) => _layers.GetValueOrDefault(plugin)?.Kind == DataLayerKind.Mod;

    /// <summary>Whether the plugin is of the mod, by name.</summary>
    public bool Is(ModKey plugin, string mod) => string.Equals(Of(plugin), mod, StringComparison.OrdinalIgnoreCase);
}
