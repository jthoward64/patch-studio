// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Exceptions;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>Which placed references the game goes on drawing from their cell's precombined meshes when a later plugin changes them.</summary>
/// <param name="records">The modlist's records.</param>
public sealed class PrecombinedReferences(RecordResolver records)
{
    private readonly IRecordReader _reader = RecordReaders.For(records.Data.Source.Release);
    private readonly ConcurrentDictionary<ModKey, Lazy<IReadOnlyDictionary<FormKey, Precombines>>> _byPlugin = [];

    /// <summary>The references among these built into their cell's precombined meshes.</summary>
    /// <remarks>
    /// The game drops a cell's precombined meshes over a reference of the plugin that adds the cell with a date after theirs, or none, so
    /// such references are left out.
    /// </remarks>
    public IReadOnlyList<IndexedReference> Of(IEnumerable<IndexedReference> references)
    {
        if (!_reader.HasPrecombines)
        {
            return [];
        }
        var built = references.Where(r => r.Kind == PlacedKinds.ObjectReference).Select(r => (Reference: r, Precombines: In(r.Cell)))
            .Where(r => r.Precombines?.References.Contains(r.Reference.Reference) == true).ToList();
        var own = records.Placed(built.Select(b => b.Reference).Where(OfCellsPlugin).Select(r => r.Reference));
        return [.. built.Where(b => !(own.GetValueOrDefault(b.Reference.Reference) is { } winner && Drops((ushort)winner.Record.VersionControl, b.Precombines!.Date))).Select(b => b.Reference)];
    }

    /// <summary>As <see cref="Of(IEnumerable{IndexedReference})"/>, for records by FormKey; one that is no placed reference is left out.</summary>
    public IReadOnlyList<IndexedReference> Of(IReadOnlyCollection<FormKey> references)
    {
        if (!_reader.HasPrecombines || references.Count == 0)
        {
            return [];
        }
        var index = records.ReferencesAsync().Result;
        return Of(references.Select(index.Find).OfType<IndexedReference>());
    }

    private static bool OfCellsPlugin(IndexedReference reference) => reference.Reference.ModKey == reference.Cell.ModKey;

    private static bool Drops(ushort reference, ushort precombines) => reference == 0 || reference > precombines;

    private Precombines? In(FormKey cell)
    {
        var cells = records.Catalog(records.Kind("Cell"));
        return cells.Find(cell) is { } winner ? _byPlugin.GetOrAdd(winner.Plugin, p => new(() => Read(p, cells))).Value.GetValueOrDefault(cell) : null;
    }

    // every cell the plugin wins from one pass, which reads the plugin through however few are wanted
    private Dictionary<FormKey, Precombines> Read(ModKey plugin, RecordCatalog cells)
    {
        var won = cells.WonBy(plugin).Select(c => c.FormKey).ToHashSet();
        var found = new Dictionary<FormKey, Precombines>();
        using var mod = new PluginReader(records.Data).Open(plugin);
        foreach (var cell in cells.Kind.In(mod).Where(c => won.Contains(c.FormKey)))
        {
            try
            {
                if (_reader.Precombines(cell) is { } precombines)
                {
                    found[cell.FormKey] = precombines;
                }
            }
            catch (RecordException)
            {
                // a cell with a field Mutagen cannot read counts as one without
            }
        }
        return found;
    }
}
