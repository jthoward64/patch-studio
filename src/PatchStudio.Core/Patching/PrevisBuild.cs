// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What the project's previs layer built, as it stands.</summary>
/// <param name="Cells">The cells whose precombined meshes it built.</param>
/// <param name="Layers">The IDs of the layers whose Edits it built them with.</param>
internal sealed record PrevisBuild(IReadOnlySet<FormKey> Cells, IReadOnlySet<string> Layers)
{
    private static readonly ConditionalWeakTable<LayerFiles, IReadOnlySet<FormKey>> Read = [];

    /// <param name="files">The layer's files.</param>
    /// <param name="release">The game.</param>
    /// <param name="layers">The IDs of the layers whose Edits it read.</param>
    public static PrevisBuild Of(LayerFiles files, GameRelease release, IReadOnlySet<string> layers) => new(Read.GetValue(files, f => CellsOf(f, release)), layers);

    private static HashSet<FormKey> CellsOf(LayerFiles files, GameRelease release)
    {
        var reader = RecordReaders.For(release);
        HashSet<FormKey> cells = [];
        foreach (var path in files.List.Keys.Where(k => !k.Contains('/', StringComparison.Ordinal)))
        {
            if (ModKey.TryFromFileName(path, out var plugin) && files.Open(path).TryGet(out var stream, out _))
            {
                using (stream)
                {
                    cells.UnionWith(reader.CombinedCells(stream, plugin));
                }
            }
        }
        return cells;
    }
}
