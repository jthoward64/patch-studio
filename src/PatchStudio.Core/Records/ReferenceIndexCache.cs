// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Records;

/// <summary>A <see cref="ReferenceIndex"/> kept in a file between sessions, built again whenever the active plugins, their order, or any one's size or time changes.</summary>
public static class ReferenceIndexCache
{
    // raised whenever what the file holds changes shape
    private const int Format = 1;

    /// <summary>The index from the file when it is current, else built from the plugins and written there.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="path">The cache file; null to build without one.</param>
    public static ReferenceIndex Get(GameData data, string? path)
    {
        if (path is null || Stamp(data) is not { } stamp)
        {
            return ReferenceIndex.Build(data);
        }
        if (Untrusted.Try(() => Load(path, stamp)) is { } cached)
        {
            return cached;
        }
        var built = ReferenceIndex.Build(data);
        if (built.Unreadable.Count == 0)
        {
            Untrusted.Try(() => Save(path, stamp, built));
        }
        return built;
    }

    // the game and each active plugin in load order with its size and time; null when a plugin's file cannot be found
    private static string? Stamp(GameData data)
    {
        var stamp = new StringBuilder().Append(Format).Append('|').Append(data.Source.Release).Append('\n');
        foreach (var plugin in data.LoadOrder.Active)
        {
            if (!data.TryGet(plugin.ModKey.FileName, out var file) || file.Source is not DataFile loose)
            {
                return null;
            }
            // a deployed link names the file it points at
            var info = new FileInfo(loose.FullPath);
            var target = info.ResolveLinkTarget(returnFinalTarget: true) as FileInfo ?? info;
            stamp.Append(plugin.ModKey.FileName).Append('|').Append(target.Length).Append('|').Append(target.LastWriteTimeUtc.Ticks).Append('\n');
        }
        return stamp.ToString();
    }

    // null when absent or written for other plugins
    private static ReferenceIndex? Load(string path, string stamp)
    {
        if (!File.Exists(path))
        {
            return null;
        }
        using var reader = new BinaryReader(File.OpenRead(path), Encoding.UTF8);
        return reader.ReadString() == stamp ? ReferenceIndex.ReadFrom(reader) : null;
    }

    // written beside and moved over, so a file cut short never stands
    private static string Save(string path, string stamp, ReferenceIndex index)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        using (var writer = new BinaryWriter(File.Create(temporary), Encoding.UTF8))
        {
            writer.Write(stamp);
            index.WriteTo(writer);
        }
        File.Move(temporary, path, overwrite: true);
        return path;
    }
}
