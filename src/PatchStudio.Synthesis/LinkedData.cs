// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.IO.Enumeration;
using System.Runtime.CompilerServices;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Synthesis;

/// <summary>A modlist's files, each its winning loose copy, as one folder of links a patcher reads as its data folder; built once per modlist's data
/// and shared by every run on it, one run at a time.</summary>
public sealed class LinkedData : IDisposable
{
    private const string Held = ".held";

    private const string Sweeping = ".sweep";

    private static readonly ConditionalWeakTable<GameData, Lazy<LinkedData>> Built = [];
    // every folder this app built, with the data it is for, so one for data no longer in use is removed
    private static readonly List<(WeakReference<GameData> Data, LinkedData Links)> Open = [];
    private static readonly Lock OpenLock = new();

    // the real file each link points at, by its path in the data folder
    private readonly Dictionary<string, string> _targets;
    // held open while the folder is in use, so a sweep from another app leaves it
    private readonly FileStream _held;

    // held: the folder's held file, which it closes should building the links fail
    private LinkedData(GameData data, string folder, FileStream held)
    {
        (Folder, _held) = (folder, held);
        _targets = data.FilesUnder("").Select(p => (Path: p, Real: data.LoosePath(p))).Where(p => p.Real is not null)
            .ToDictionary(p => p.Path, p => p.Real!, StringComparer.Ordinal);
        foreach (var (path, real) in _targets)
        {
            Link(path, real);
        }
    }

    /// <summary>The folder of links.</summary>
    public string Folder { get; }

    /// <summary>Taken for the whole of a run, so runs on the folder take turns.</summary>
    public Lock Gate { get; } = new();

    /// <summary>The data's folder of links, built under the cache the first time it is asked for; folders no app holds any more, and this app's for
    /// data no longer in use, are removed.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="cache">Where Synthesis keeps its work.</param>
    public static LinkedData For(GameData data, string cache)
    {
        ArgumentNullException.ThrowIfNull(data);
        var built = Built.GetValue(data, d => new Lazy<LinkedData>(() => Build(d, cache)));
        try
        {
            return built.Value;
        }
        catch when (Built.TryGetValue(data, out var cached) && ReferenceEquals(cached, built))
        {
            Built.Remove(data);
            throw;
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "the links own the held file and close it, or it is closed when building them fails")]
    private static LinkedData Build(GameData data, string cache)
    {
        var root = Path.Combine(cache, "data");
        lock (OpenLock)
        {
            foreach (var gone in Open.Where(o => !o.Data.TryGetTarget(out _)).ToList())
            {
                Open.Remove(gone);
                gone.Links.Dispose();
            }
            var folder = Path.Combine(root, Guid.NewGuid().ToString("N"));
            FileStream? held = null;
            try
            {
                Directory.CreateDirectory(root);
                using (Exclusive(Path.Combine(root, Sweeping)))
                {
                    Sweep(root);
                    Directory.CreateDirectory(folder);
                    held = new FileStream(Path.Combine(folder, Held), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
                }
                var links = new LinkedData(data, folder, held);
                Open.Add((new WeakReference<GameData>(data), links));
                return links;
            }
            catch
            {
                held?.Dispose();
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
                throw;
            }
        }
    }

    // taken by every app while it sweeps the folders or makes one, so none sweeps a folder another is making
    private static FileStream Exclusive(string path)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited.Elapsed < TimeSpan.FromSeconds(30))
            {
                Thread.Sleep(50);
            }
        }
    }

    /// <summary>The size and last write time of every real file a link points at, read side by side.</summary>
    public IReadOnlyDictionary<string, (long Size, DateTime Written)> Stamps()
    {
        var stamps = new ConcurrentDictionary<string, (long, DateTime)>(StringComparer.Ordinal);
        Parallel.ForEach(_targets.Values, target => stamps[target] = Stamp(target));
        return stamps;
    }

    /// <summary>The real files whose size or last write time is not what the stamps hold, read side by side.</summary>
    public static IReadOnlyList<string> Changed(IReadOnlyDictionary<string, (long Size, DateTime Written)> stamps)
    {
        ArgumentNullException.ThrowIfNull(stamps);
        var changed = new ConcurrentBag<string>();
        Parallel.ForEach(stamps, stamp =>
        {
            if (Stamp(stamp.Key) != stamp.Value)
            {
                changed.Add(stamp.Key);
            }
        });
        return [.. changed.Order(StringComparer.Ordinal)];
    }

    /// <summary>Takes out every file a run wrote into the folder, puts back every link it removed or wrote over, and removes folders it left empty.</summary>
    /// <returns>The files it wrote, by their path in the data folder.</returns>
    public IReadOnlyDictionary<string, byte[]> Restore()
    {
        var written = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var linked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (file, link) in Entries(Folder).ToList())
        {
            var path = Path.GetRelativePath(Folder, file).Replace('\\', '/');
            if (link)
            {
                linked.Add(path);
                continue;
            }
            if (path == Held)
            {
                continue;
            }
            written[path] = File.ReadAllBytes(file);
            File.Delete(file);
        }
        foreach (var (path, real) in _targets.Where(t => !linked.Contains(t.Key)))
        {
            Link(path, real);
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

    // a file gone reads as no size at no time
    private static (long, DateTime) Stamp(string path)
    {
        var info = new FileInfo(path);
        return info.Exists ? (info.Length, info.LastWriteTimeUtc) : (-1, DateTime.MinValue);
    }

    // every file under the folder, and whether it is a link, told by the directory listing alone
    private static FileSystemEnumerable<(string Path, bool Link)> Entries(string folder) =>
        new(folder, (ref entry) => (entry.ToFullPath(), (entry.Attributes & FileAttributes.ReparsePoint) != 0), new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
        {
            ShouldIncludePredicate = (ref entry) => !entry.IsDirectory,
        };

    private void Link(string path, string real)
    {
        var link = Path.Combine(Folder, path.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, real);
    }

    /// <summary>Removes the folder.</summary>
    public void Dispose()
    {
        _held.Dispose();
        if (Directory.Exists(Folder))
        {
            Directory.Delete(Folder, recursive: true);
        }
    }

    // a folder whose held file no app holds open is left over
    private static void Sweep(string root)
    {
        if (!Directory.Exists(root))
        {
            return;
        }
        foreach (var folder in Directory.EnumerateDirectories(root))
        {
            try
            {
                new FileStream(Path.Combine(folder, Held), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None).Dispose();
            }
            catch (IOException)
            {
                continue;
            }
            Directory.Delete(folder, recursive: true);
        }
    }
}
