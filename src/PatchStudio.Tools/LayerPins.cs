// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.VirtualFolder;

namespace PatchStudio.Tools;

/// <summary>The files of layers, kept where they are until disposed, such as while they are mounted.</summary>
public sealed class LayerPins : IDisposable
{
    private readonly List<PinnedFiles> _pinned = [];

    /// <param name="layers">The layers' files, lowest first.</param>
    /// <exception cref="Core.ProblemException">A file is gone or changed.</exception>
    public LayerPins(IEnumerable<LayerFiles> layers)
    {
        ArgumentNullException.ThrowIfNull(layers);
        try
        {
            foreach (var layer in layers)
            {
                _pinned.Add(layer.Pin().Unwrap());
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>The files, a later layer's over an earlier one's.</summary>
    public IEnumerable<(string Path, FolderFile File)> Files => _pinned.SelectMany(p => p.Files).GroupBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
        .Select(f => f.Last()).Select(f => (f.Key, new FolderFile(f.Value.Real, f.Value.File.Written)));

    public void Dispose() => _pinned.ForEach(p => p.Dispose());
}
