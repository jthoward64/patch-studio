// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>Cells a previs layer was to build and left as they are.</summary>
/// <param name="Layer">The layer's name.</param>
/// <param name="Cells">The cells.</param>
/// <param name="Missing">The plugins outside the load order whose records they, or cells near them, use; none for outdoor cells whose block has no
/// center cell.</param>
public sealed record CellsSkipped(string Layer, IReadOnlyList<FormKey> Cells, IReadOnlyList<ModKey> Missing) : Problem
{
    /// <summary>The setting a run keeps its skipped cells in: a row for each, the cell and then the plugins it misses.</summary>
    public const string Setting = "skipped";

    /// <summary>The rows a run keeps.</summary>
    /// <param name="skipped">The cells, each with the plugins it misses.</param>
    public static IReadOnlyList<TableRow> Rows(IReadOnlyDictionary<FormKey, IReadOnlyList<ModKey>> skipped)
    {
        ArgumentNullException.ThrowIfNull(skipped);
        return [.. skipped.Select(s => new TableRow([s.Key.ToString(), .. s.Value.Select(m => m.FileName.String)]))];
    }

    /// <summary>What a run skipped, one for each reason.</summary>
    /// <param name="layer">The layer's name.</param>
    /// <param name="settings">What the run keeps.</param>
    public static IReadOnlyList<CellsSkipped> Of(string layer, IReadOnlyDictionary<string, object> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.GetValueOrDefault(Setting) is not IReadOnlyList<TableRow> rows ? []
            : [.. rows.GroupBy(r => r.Cells.Count > 1).OrderByDescending(g => g.Key).Select(g => new CellsSkipped(
                layer, [.. g.Select(r => FormKey.Factory(r.Cells[0]))],
                [.. g.SelectMany(r => r.Cells.Skip(1)).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).Select(m => ModKey.FromFileName(m))]))];
    }

    public bool Equals(CellsSkipped? other) => base.Equals(other) && Layer == other.Layer && Cells.SequenceEqual(other.Cells) && Missing.SequenceEqual(other.Missing);

    public override int GetHashCode() => HashCode.Combine(Layer, Cells.Count, Missing.Count);
}
