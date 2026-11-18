// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.IO.Enumeration;

namespace PatchStudio.Core.Modlists.Scanning;

/// <summary>Lists the files a layer contributes to the data folder.</summary>
/// <param name="managedRoots">Folders a mod manager deploys from; links into them are deployed copies.</param>
internal sealed class LayerScanner(IEnumerable<string> managedRoots)
{
    private static readonly EnumerationOptions Enumeration = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.None,
    };

    private readonly HashSet<string> _managed = new(managedRoots, SymbolicLinks.PathComparer);

    public IReadOnlyList<DataFile> Scan(DataLayer layer)
    {
        if (!Directory.Exists(layer.Root))
        {
            return [];
        }
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(layer.Root));
        var files = new ConcurrentBag<string>();
        ScanDirectory(root, root, layer.Map, files);
        return
        [
            .. files.Order(StringComparer.Ordinal)
                .Select(path => layer.Map.ToDataPath(path) is { } dataPath ? new DataFile(dataPath, layer, path) : (DataFile?)null)
                .OfType<DataFile>(),
        ];
    }

    // one folder at a time, its subfolders in parallel: a deployed data folder can hold hundreds of thousands of links
    private void ScanDirectory(string directory, string root, IDataPathMap map, ConcurrentBag<string> files)
    {
        var subdirectories = new List<string>();
        var entries = new FileSystemEnumerable<(string Path, bool IsDirectory)>(
            directory, (ref entry) => (entry.ToFullPath(), entry.IsDirectory), Enumeration)
        {
            ShouldIncludePredicate = (ref entry) => entry.IsDirectory
                ? map.EntersDirectory(LayerPath(ref entry, root)) && EntersDirectory(ref entry, map, root)
                : IncludesFile(ref entry, map),
        };
        foreach (var (path, isDirectory) in entries)
        {
            if (isDirectory)
            {
                subdirectories.Add(path);
            }
            else
            {
                files.Add(DataPath.Normalize(path[(root.Length + 1)..]));
            }
        }
        Parallel.ForEach(subdirectories, subdirectory => ScanDirectory(subdirectory, root, map, files));
    }

    private bool IncludesFile(ref FileSystemEntry entry, IDataPathMap map)
    {
        if (!SymbolicLinks.IsLink(ref entry))
        {
            return true;
        }
        var target = SymbolicLinks.Target(ref entry);
        return map.FollowsLinks && !SymbolicLinks.IsUnderAny(target, _managed) && File.Exists(target);
    }

    // a directory link back into its own layer is an alias of content enumerated anyway
    private bool EntersDirectory(ref FileSystemEntry entry, IDataPathMap map, string root)
    {
        if (!SymbolicLinks.IsLink(ref entry))
        {
            return true;
        }
        var target = SymbolicLinks.Target(ref entry);
        return map.FollowsLinks
            && !SymbolicLinks.IsUnder(target, root)
            && !SymbolicLinks.IsUnderAny(target, _managed)
            && !SymbolicLinks.IsUnder(entry.ToFullPath(), target);
    }

    private static string LayerPath(ref FileSystemEntry entry, string root) => DataPath.Normalize(entry.ToFullPath()[(root.Length + 1)..]);
}
