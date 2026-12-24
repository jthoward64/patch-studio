// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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

    /// <returns>
    /// The files that reach the data folder, of two at one path in any case the later the one there, and the paths of those that go to the game's folder
    /// outside it.
    /// </returns>
    public (IReadOnlyList<DataFile> Data, IReadOnlyList<string> Game) Scan(DataLayer layer)
    {
        if (!Directory.Exists(layer.Root))
        {
            return ([], []);
        }
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(layer.Root));
        var files = new List<string>();
        ScanDirectory(root, root, layer.Map).AddTo(files);
        return ([.. layer.Map.Place(files).Select(f => new DataFile(f.DataPath, layer, f.LayerPath))], [.. layer.Map.PlaceInGame(files).Select(f => f.GamePath)]);
    }

    // one folder at a time, its subfolders in parallel: a deployed data folder can hold hundreds of thousands of links
    private Listing ScanDirectory(string directory, string root, IDataPathMap map)
    {
        var files = new List<string>();
        var subdirectories = new List<string>();
        var entries = new FileSystemEnumerable<(string Path, bool IsDirectory)>(
            directory, (ref entry) => (entry.ToFullPath(), entry.IsDirectory), Enumeration)
        {
            ShouldIncludePredicate = (ref entry) => entry.IsDirectory
                ? !entry.FileName.Equals(Export.DisabledBuilds.Folder, StringComparison.OrdinalIgnoreCase) && map.EntersDirectory(LayerPath(ref entry, root)) && EntersDirectory(ref entry, map, root)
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
        var folders = new Listing[subdirectories.Count];
        Parallel.For(0, folders.Length, i => folders[i] = ScanDirectory(subdirectories[i], root, map));
        return new Listing(files, folders);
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

    // a folder's files and subfolders, in the order the file system lists them
    private sealed record Listing(List<string> Files, Listing[] Folders)
    {
        public void AddTo(List<string> files)
        {
            files.AddRange(Files);
            for (var i = Folders.Length - 1; i >= 0; i--)
            {
                Folders[i].AddTo(files);
            }
        }
    }
}
