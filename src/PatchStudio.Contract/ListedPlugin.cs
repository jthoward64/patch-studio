// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A plugin the load order lists, enabled or not.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Enabled">Whether the load order enables it.</param>
/// <param name="Header">Its header; null when it is not installed or could not be read.</param>
/// <param name="Problem">Why it cannot load, if it cannot.</param>
/// <param name="Master">The master that is not active before it, for <see cref="PluginProblem.MasterNotLoaded"/>.</param>
public sealed record ListedPlugin(ModKey Plugin, bool Enabled, PluginHeader? Header, PluginProblem? Problem, ModKey? Master)
{
    /// <summary>Its masters in the order its header gives them; empty when it could not be read.</summary>
    public IReadOnlyList<ModKey> Masters => Header?.Masters ?? [];

    /// <summary>Whether the game loads it.</summary>
    public bool Active => Enabled && Problem is null;
}
