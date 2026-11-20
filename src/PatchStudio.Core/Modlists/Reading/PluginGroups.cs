// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Meta;

namespace PatchStudio.Core.Modlists.Reading;

/// <summary>The labels of each plugin's top-level groups, read once, on first ask.</summary>
public sealed class PluginGroups(GameData data)
{
    private readonly ConcurrentDictionary<ModKey, Lazy<IReadOnlySet<RecordType>?>> _labels = [];
    private readonly GameConstants _constants = GameConstants.Get(data.Source.Release);

    /// <returns>Null when the plugin's groups cannot be told: it is missing, unreadable, or not laid out as a plugin of the game.</returns>
    public IReadOnlySet<RecordType>? Of(ModKey plugin) => _labels.GetOrAdd(plugin, p => new(() => Read(p))).Value;

    private IReadOnlySet<RecordType>? Read(ModKey plugin)
    {
        if (!data.TryGet(plugin.FileName, out var file))
        {
            return null;
        }
        try
        {
            using var stream = data.OpenRead(file);
            return PluginGroupLabels.Read(stream, _constants);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
