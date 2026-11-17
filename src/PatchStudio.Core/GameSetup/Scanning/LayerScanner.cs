// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Enumeration;

namespace PatchStudio.Core.GameSetup.Scanning;

/// <summary>Lists the files a layer contributes to the data folder.</summary>
/// <param name="managedRoots">Folders a mod manager deploys from; links into them are deployed copies.</param>
internal sealed class LayerScanner(IEnumerable<string> managedRoots)
{
    private static readonly EnumerationOptions Enumeration = new()
    {
        RecurseSubdirectories = true,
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
        var map = layer.Map;
        var paths = new FileSystemEnumerable<string>(root, (ref entry) => LayerPath(ref entry, root), Enumeration)
        {
            ShouldIncludePredicate = (ref entry) => !entry.IsDirectory && IncludesFile(ref entry, map),
            ShouldRecursePredicate = (ref entry) => map.EntersDirectory(LayerPath(ref entry, root)) && EntersDirectory(ref entry, map, root),
        };
        return [.. paths.Select(path => map.ToDataPath(path) is { } dataPath ? new DataFile(dataPath, layer, path) : (DataFile?)null).OfType<DataFile>()];
    }

    private bool IncludesFile(ref FileSystemEntry entry, IDataPathMap map)
    {
        if (!SymbolicLinks.IsLink(ref entry))
        {
            return true;
        }
        var target = SymbolicLinks.Target(ref entry);
        return map.FollowsLinks && File.Exists(target) && !SymbolicLinks.IsUnderAny(target, _managed);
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
