// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Modlists.LoadOrder;

/// <summary>A plugin in the load order.</summary>
/// <param name="ModKey">The plugin's name.</param>
/// <param name="Enabled">Whether the load order enables it.</param>
/// <param name="File">Where it comes from, when present.</param>
/// <param name="Header">Its header; null when it is not installed or could not be read.</param>
/// <param name="Problem">Why it cannot load, if it cannot.</param>
/// <param name="Master">The master that is not loaded, for <see cref="PluginProblem.MasterNotLoaded"/>.</param>
public sealed record Plugin(ModKey ModKey, bool Enabled, DataFile? File, PluginHeader? Header, PluginProblem? Problem, ModKey? Master)
{
    /// <summary>Its masters, empty when it could not be read.</summary>
    public IReadOnlyList<ModKey> Masters => Header?.Masters ?? [];

    public bool Active => Enabled && Problem is null;
}
