// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Globalization;
using System.IO.Enumeration;
using System.Runtime.CompilerServices;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Synthesis;

/// <summary>A modlist's files, each its winning loose copy, as one folder of links a patcher reads as its data folder; built once per modlist's data
/// and shared by every run on it.</summary>
public sealed class LinkedData
{
    private static readonly ConditionalWeakTable<GameData, LinkedData> Built = [];
    private readonly GameData _data;
    // the real file each link points at
    private readonly List<string> _targets;

    private LinkedData(GameData data, string folder)
    {
        (_data, Folder) = (data, folder);
        Directory.CreateDirectory(folder);
        _targets = [.. data.FilesUnder("").Select(Link).OfType<string>()];
    }

    /// <summary>The folder of links.</summary>
    public string Folder { get; }

    /// <summary>The data's folder of links, built under the cache the first time it is asked for; folders an app no longer running left are removed.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="cache">Where Synthesis keeps its work.</param>
    public static LinkedData For(GameData data, string cache)
    {
        ArgumentNullException.ThrowIfNull(data);
        return Built.GetValue(data, d =>
        {
            var root = Path.Combine(cache, "data");
            Sweep(root);
            return new LinkedData(d, Path.Combine(root, $"{Environment.ProcessId.ToString(CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}"));
        });
    }

    /// <summary>The size and last write time of every real file a link points at, read side by side.</summary>
    public IReadOnlyDictionary<string, (long Size, DateTime Written)> Stamps()
    {
        var stamps = new System.Collections.Concurrent.ConcurrentDictionary<string, (long, DateTime)>(StringComparer.Ordinal);
        Parallel.ForEach(_targets, target => stamps[target] = Stamp(target));
        return stamps;
    }

    /// <summary>The real files whose size or last write time is not what the stamps hold, read side by side.</summary>
    public static IReadOnlyList<string> Changed(IReadOnlyDictionary<string, (long Size, DateTime Written)> stamps)
    {
        ArgumentNullException.ThrowIfNull(stamps);
        var changed = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(stamps, stamp =>
        {
            if (Stamp(stamp.Key) != stamp.Value)
            {
                changed.Add(stamp.Key);
            }
        });
        return [.. changed.Order(StringComparer.Ordinal)];
    }

    // a file gone reads as no size at no time
    private static (long, DateTime) Stamp(string path)
    {
        var info = new FileInfo(path);
        return info.Exists ? (info.Length, info.LastWriteTimeUtc) : (-1, DateTime.MinValue);
    }

    /// <summary>Takes out every file a run wrote into the folder, putting back a link it wrote over, and removes folders it left empty.</summary>
    /// <returns>The files, by their path in the data folder.</returns>
    public IReadOnlyDictionary<string, byte[]> Restore()
    {
        var written = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Unlinked(Folder).ToList())
        {
            var path = Path.GetRelativePath(Folder, file).Replace('\\', '/');
            written[path] = File.ReadAllBytes(file);
            File.Delete(file);
            _ = Link(path);
        }
        foreach (var folder in Directory.EnumerateDirectories(Folder, "*", SearchOption.AllDirectories).OrderByDescending(f => f.Length).ToList())
        {
            if (!Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
        return written;
    }

    // the files under the folder that are not links, told apart by the directory listing alone
    private static FileSystemEnumerable<string> Unlinked(string folder) => new(folder, (ref entry) => entry.ToFullPath(), new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
    {
        ShouldIncludePredicate = (ref entry) => !entry.IsDirectory && (entry.Attributes & FileAttributes.ReparsePoint) == 0,
    };

    // a link to the winning loose copy of the data path, returning the file it points at; none for a file only an archive holds, as archives are
    // among the links
    private string? Link(string path)
    {
        if (_data.LoosePath(path) is not { } real)
        {
            return null;
        }
        var link = Path.Combine(Folder, path.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, real);
        return real;
    }

    // a folder is named after the app that made it, and one whose app has ended is left over
    private static void Sweep(string root)
    {
        if (!Directory.Exists(root))
        {
            return;
        }
        foreach (var folder in Directory.EnumerateDirectories(root))
        {
            if (int.TryParse(Path.GetFileName(folder).Split('-')[0], CultureInfo.InvariantCulture, out var app) && !Running(app))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    private static bool Running(int app)
    {
        try
        {
            using var process = Process.GetProcessById(app);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
