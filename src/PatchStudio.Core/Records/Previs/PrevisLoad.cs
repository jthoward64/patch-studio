// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>What the precombine rules judge.</summary>
/// <param name="Cells">Every cell of the active plugins.</param>
/// <param name="References">The versions of each reference a winning cell combines, in load order.</param>
/// <param name="Combinable">The statics and static collections.</param>
/// <param name="Bases">The versions of each static or static collection more than one plugin holds, in load order.</param>
/// <param name="Plugins">The active plugins.</param>
/// <param name="Game">The game's own plugins, whose faults are not reported.</param>
/// <param name="Deleted">The references winning cells' previs shows and hides that the load order leaves deleted, each with the plugin that deletes it.</param>
/// <param name="File">Where a precombined mesh or tome is read from; null when it is missing.</param>
/// <param name="SameAsMaster">Whether a plugin's version of a reference is its master's but for the record header.</param>
internal sealed record PrevisLoad(
    IReadOnlyList<PrevisCell> Cells, IReadOnlyDictionary<FormKey, IReadOnlyList<PrevisReferenceVersion>> References, IReadOnlySet<FormKey> Combinable,
    IReadOnlyDictionary<FormKey, IReadOnlyList<PrevisBaseVersion>> Bases, IReadOnlyDictionary<ModKey, PrevisPlugin> Plugins, IReadOnlySet<ModKey> Game,
    IReadOnlyDictionary<FormKey, ModKey> Deleted,
    Func<string, PrevisMeshFile?> File, Func<FormKey, ModKey, bool> SameAsMaster)
{
    /// <summary>The versions of references in cells whose precombines were built without the plugins that add them, in load order.</summary>
    public IReadOnlyList<PrevisAdded> Added { get; init; } = [];

    /// <summary>Whether a mod installs a plugin.</summary>
    /// <param name="plugin">The plugin.</param>
    /// <param name="folder">The mod's root.</param>
    public bool From(ModKey plugin, string folder) => string.Equals(Plugins.GetValueOrDefault(plugin)?.Folder, folder, StringComparison.Ordinal);
}
