// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Enumeration;

namespace PatchStudio.Core.GameSetup;

/// <param name="Path">Relative to the data folder, <c>/</c> separated.</param>
/// <param name="Layer">The layer that wins this path.</param>
/// <param name="LayerPath">Where the file is within the layer's root.</param>
public readonly record struct DataFile(string Path, DataLayer Layer, string LayerPath)
{
    public string FullPath => System.IO.Path.Combine(Layer.Root, LayerPath);
}

/// <summary>The data folder as the game sees it: every loose file, resolved to the layer that wins it.</summary>
public sealed class DataFileIndex
{
    private static readonly EnumerationOptions Enumeration = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.None,
    };

    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private readonly Dictionary<string, DataFile> _files;

    private DataFileIndex(Dictionary<string, DataFile> files) => _files = files;

    public int Count => _files.Count;

    public IEnumerable<DataFile> Files => _files.Values;

    public static DataFileIndex Build(DataSource source)
    {
        var managed = new HashSet<string>(source.ManagedRoots, PathComparer);
        var perLayer = new DataFile[source.Layers.Count][];
        Parallel.For(0, perLayer.Length, i => perLayer[i] = Enumerate(source.Layers[i], managed));

        var files = new Dictionary<string, DataFile>(perLayer.Sum(p => p.Length), StringComparer.OrdinalIgnoreCase);
        foreach (var layer in perLayer)
        {
            foreach (var file in layer)
            {
                files[file.Path] = file;
            }
        }
        return new DataFileIndex(files);
    }

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <param name="file">The winning file, when there is one.</param>
    public bool TryGet(string path, out DataFile file) => _files.TryGetValue(Normalize(path), out file);

    private static DataFile[] Enumerate(DataLayer layer, HashSet<string> managed)
    {
        if (!Directory.Exists(layer.Root))
        {
            return [];
        }
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(layer.Root));
        var map = layer.Map;
        var paths = new FileSystemEnumerable<string>(root, (ref entry) => LayerPath(ref entry, root), Enumeration)
        {
            ShouldIncludePredicate = (ref entry) =>
                !entry.IsDirectory
                && (!IsLink(ref entry) || (map.FollowsLinks && LinkTarget(ref entry) is var target && File.Exists(target) && !IsManaged(target, managed))),
            // a directory link back into its own layer is an alias of content enumerated anyway
            ShouldRecursePredicate = (ref entry) =>
                map.EntersDirectory(LayerPath(ref entry, root))
                && (!IsLink(ref entry)
                    || (map.FollowsLinks && LinkTarget(ref entry) is var target
                        && !IsUnder(target, root) && !IsManaged(target, managed) && !IsUnder(entry.ToFullPath(), target))),
        };
        var files = new List<DataFile>();
        foreach (var layerPath in paths)
        {
            if (layer.Map.ToDataPath(layerPath) is { } dataPath)
            {
                files.Add(new DataFile(dataPath, layer, layerPath));
            }
        }
        return [.. files];
    }

    private static string LayerPath(ref FileSystemEntry entry, string root) => Normalize(entry.ToFullPath()[(root.Length + 1)..]);

    private static bool IsLink(ref FileSystemEntry entry) => (entry.Attributes & FileAttributes.ReparsePoint) != 0;

    private static string LinkTarget(ref FileSystemEntry entry)
    {
        var full = entry.ToFullPath();
        var target = new FileInfo(full).LinkTarget ?? full;
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(target, Path.GetDirectoryName(full)!));
    }

    private static bool IsManaged(string path, HashSet<string> managed)
    {
        for (var directory = path; directory is not null; directory = Path.GetDirectoryName(directory))
        {
            if (managed.Contains(directory))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsUnder(string path, string root) =>
        path.StartsWith(root, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
        && (path.Length == root.Length || Path.EndsInDirectorySeparator(root) || path[root.Length] == Path.DirectorySeparatorChar);

    private static string Normalize(string path) => path.Replace('\\', '/').TrimStart('/');
}
