// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Caching;

/// <summary>What a cache read from the load order's plugins was built from: the game and each active plugin in order with its size and time.</summary>
public static class LoadOrderStamp
{
    /// <param name="data">The modlist's data.</param>
    /// <param name="format">The cache's own format, raised whenever what it holds changes shape.</param>
    /// <returns>Null when a plugin's file cannot be found.</returns>
    public static string? Of(GameData data, int format) => Of(data, format, plugin => FileStamp.Of(plugin.FullPath));

    /// <summary>As <see cref="Of(GameData, int)"/>, with each plugin as it was when the data was read, whatever was written since.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="format">The cache's own format.</param>
    public static string? AsRead(GameData data, int format)
    {
        ArgumentNullException.ThrowIfNull(data);
        return Of(data, format, plugin => data.Stamp(plugin.Path)?.Stamp);
    }

    private static string? Of(GameData data, int format, Func<DataFile, FileStamp?> stampOf)
    {
        var stamp = new StringBuilder().Append(format.ToString(CultureInfo.InvariantCulture)).Append('|').Append(data.Source.Release).Append('\n');
        foreach (var plugin in data.LoadOrder.Active)
        {
            if (!data.TryGet(plugin.ModKey.FileName, out var file) || file.Source is not DataFile loose || stampOf(loose) is not { } at)
            {
                return null;
            }
            stamp.Append(plugin.ModKey.FileName).Append('|').Append(at.Length).Append('|').Append(at.Ticks).Append('\n');
        }
        return stamp.ToString();
    }
}
