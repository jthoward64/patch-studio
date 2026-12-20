// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Scanning;

namespace PatchStudio.Core.Modlists;

/// <summary>The data folder as the game sees it: every loose file, resolved to the layer that wins it.</summary>
public sealed class DataFileIndex
{
    private readonly IReadOnlyList<(DataLayer Layer, (IReadOnlyList<DataFile> Data, IReadOnlyList<string> Game) Files)> _layers;
    private readonly Dictionary<string, DataFile> _files;

    private DataFileIndex(IReadOnlyList<(DataLayer Layer, (IReadOnlyList<DataFile> Data, IReadOnlyList<string> Game) Files)> layers)
    {
        _layers = layers;
        GameFiles = layers.SelectMany(l => l.Files.Game).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _files = new Dictionary<string, DataFile>(layers.Sum(l => l.Files.Data.Count), StringComparer.OrdinalIgnoreCase);
        foreach (var file in layers.SelectMany(l => l.Files.Data))
        {
            if (_files.TryGetValue(file.Path, out var beaten))
            {
                Shadowed.Add(_shadowed, file.Path, beaten);
            }
            _files[file.Path] = file;
        }
    }

    private readonly Dictionary<string, List<DataFile>> _shadowed = [with(StringComparer.OrdinalIgnoreCase)];

    public int Count => _files.Count;

    public IEnumerable<DataFile> Files => _files.Values;

    /// <summary>The files the layers put in the game's folder outside its data folder, relative to the game's folder.</summary>
    public IReadOnlySet<string> GameFiles { get; }

    public static DataFileIndex Build(DataSource source)
    {
        var scanner = new LayerScanner(source.ManagedRoots);
        var perLayer = new (IReadOnlyList<DataFile>, IReadOnlyList<string>)[source.Layers.Count];
        Parallel.For(0, perLayer.Length, i => perLayer[i] = scanner.Scan(source.Layers[i]));
        return new DataFileIndex([.. source.Layers.Zip(perLayer)]);
    }

    /// <summary>The index of a source with only some of this index's layers, without rescanning them.</summary>
    public DataFileIndex ForLayersOf(DataSource subset)
    {
        var kept = subset.Layers.ToHashSet();
        return new DataFileIndex([.. _layers.Where(l => kept.Contains(l.Layer))]);
    }

    /// <summary>The layers holding a file whose data path matches, winning or not, lowest first.</summary>
    public IEnumerable<DataLayer> Holding(Func<string, bool> path) => _layers.Where(l => l.Files.Data.Any(f => path(f.Path))).Select(l => l.Layer);

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <param name="file">The winning file, when there is one.</param>
    public bool TryGet(string path, out DataFile file) => _files.TryGetValue(DataPath.Normalize(path), out file);

    /// <param name="path">Relative to the data folder; either separator, any case.</param>
    /// <returns>Every layer's file at the path, lowest priority first, so the winner last.</returns>
    public IReadOnlyList<DataFile> All(string path) => Shadowed.All(_files, _shadowed, DataPath.Normalize(path));
}
