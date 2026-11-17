// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.Scanning;

namespace PatchStudio.Core.GameSetup;

/// <summary>The data folder as the game sees it: every loose file, resolved to the layer that wins it.</summary>
public sealed class DataFileIndex
{
    private readonly Dictionary<string, DataFile> _files;

    private DataFileIndex(Dictionary<string, DataFile> files) => _files = files;

    public int Count => _files.Count;

    public IEnumerable<DataFile> Files => _files.Values;

    public static DataFileIndex Build(DataSource source)
    {
        var scanner = new LayerScanner(source.ManagedRoots);
        var perLayer = new IReadOnlyList<DataFile>[source.Layers.Count];
        Parallel.For(0, perLayer.Length, i => perLayer[i] = scanner.Scan(source.Layers[i]));

        var files = new Dictionary<string, DataFile>(perLayer.Sum(p => p.Count), StringComparer.OrdinalIgnoreCase);
        foreach (var file in perLayer.SelectMany(layer => layer))
        {
            files[file.Path] = file;
        }
        return new DataFileIndex(files);
    }

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <param name="file">The winning file, when there is one.</param>
    public bool TryGet(string path, out DataFile file) => _files.TryGetValue(DataPath.Normalize(path), out file);
}
