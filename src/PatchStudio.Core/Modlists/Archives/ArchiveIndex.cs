// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.LoadOrder;

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>The files inside the archives the game loads, resolved to the archive that wins each. Loose files beat all of them.</summary>
public sealed class ArchiveIndex
{
    private readonly Dictionary<string, ArchivedFile> _files;

    private ArchiveIndex(IReadOnlyList<DataFile> archives, IReadOnlyList<DataFile> unreadable, Dictionary<string, ArchivedFile> files)
    {
        Archives = archives;
        Unreadable = unreadable;
        _files = files;
    }

    /// <summary>The archives the game loads, lowest priority first.</summary>
    public IReadOnlyList<DataFile> Archives { get; }

    /// <summary>Loaded archives whose contents could not be listed.</summary>
    public IReadOnlyList<DataFile> Unreadable { get; }

    public int Count => _files.Count;

    public IEnumerable<ArchivedFile> Files => _files.Values;

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <param name="file">The winning file, when there is one.</param>
    public bool TryGet(string path, out ArchivedFile file) => _files.TryGetValue(DataPath.Normalize(path), out file!);

    public static ArchiveIndex Build(DataSource source, DataFileIndex loose, PluginLoadOrder order) =>
        Build(LoadedArchives.Select(source, loose, order), archive => ArchiveContents.List(source.Release, archive));

    /// <summary>The index of a source with fewer mods than this one's: this one when the same archives load, else built again.</summary>
    public ArchiveIndex For(DataSource subset, DataFileIndex loose, PluginLoadOrder order)
    {
        var loaded = LoadedArchives.Select(subset, loose, order);
        return loaded.Select(a => a.FullPath).SequenceEqual(Archives.Select(a => a.FullPath), StringComparer.Ordinal)
            ? this
            : Build(loaded, archive => ArchiveContents.List(subset.Release, archive));
    }

    /// <param name="archives">Lowest priority first.</param>
    /// <param name="list">The paths inside an archive, or null when it cannot be read.</param>
    internal static ArchiveIndex Build(IReadOnlyList<DataFile> archives, Func<DataFile, IReadOnlyList<string>?> list)
    {
        var contents = new IReadOnlyList<string>?[archives.Count];
        Parallel.For(0, archives.Count, i => contents[i] = list(archives[i]));

        var files = new Dictionary<string, ArchivedFile>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < archives.Count; i++)
        {
            foreach (var path in contents[i] ?? [])
            {
                var normalized = DataPath.Normalize(path);
                files[normalized] = new ArchivedFile(normalized, archives[i]);
            }
        }
        return new ArchiveIndex(archives, [.. archives.Where((_, i) => contents[i] is null)], files);
    }
}
