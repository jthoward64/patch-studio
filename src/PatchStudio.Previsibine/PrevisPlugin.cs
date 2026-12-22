// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;

namespace PatchStudio.Previsibine;

/// <summary>The plugin that ships a run's files: an override of each cell built, with the fields that tie it to them.</summary>
public static class PrevisPlugin
{
    /// <summary>Writes it.</summary>
    /// <param name="masters">What the run's form ids are numbered by; the last is the plugin.</param>
    /// <param name="links">The load order the cells were read from.</param>
    /// <param name="cells">The cells the run was given, in its order, each with whether it was built.</param>
    /// <param name="output">What the run made.</param>
    /// <param name="day">When it was built, stamped as PCMB and VISI.</param>
    /// <returns>The plugin's bytes.</returns>
    /// <exception cref="ArgumentException">The output is not of those cells.</exception>
    public static byte[] Write(
        PrevisMasters masters, ILinkCache<IFallout4Mod, IFallout4ModGetter> links, IReadOnlyList<(FormKey Cell, bool Build)> cells, PrevisOutput output, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(masters);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(output);
        var built = cells.Where(c => c.Build).Select(c => c.Cell).ToList();
        if (built.Count != output.Cells.Count || built.Zip(output.Cells).Any(p => p.First.ID != p.Second.FormId))
        {
            throw new ArgumentException("the output is not of the cells built", nameof(output));
        }
        var mod = new Fallout4Mod(masters.Order[^1], Fallout4Release.Fallout4);
        var stamp = PrevisStamp.Of(day);
        foreach (var (key, made) in built.Zip(output.Cells))
        {
            var cell = (Cell)links.ResolveContext<ICell, ICellGetter>(key).GetOrAddAsOverride(mod);
            if (made.Combined is { } meshes)
            {
                cell.PreCombinedFilesTimestamp = stamp;
                cell.CombinedMeshes.SetTo(meshes.Select(m => m.Key));
                cell.CombinedMeshReferences.SetTo(meshes.SelectMany(m => m.Refs.Select(r => new CellCombinedMeshReference { Reference = new FormLink<IPlacedObjectGetter>(masters.Key(r)), CombinedMesh = m.Key })));
            }
            if (made.Physics is { } physics)
            {
                cell.PreVisFilesTimestamp = stamp;
                cell.PhysicsReferences = [.. physics.Select(r => new FormLink<IPlacedThingGetter>(masters.Key(r)))];
            }
            if (made.InTomeOf is { } centre)
            {
                cell.InPreVisFileOf.SetTo(cells.Single(c => c.Cell.ID == centre).Cell);
            }
        }
        mod.ModHeader.MasterReferences.SetTo(masters.Order.Take(masters.Order.Count - 1).Select(m => new MasterReference { Master = m }));
        using var written = new MemoryStream();
        mod.WriteToBinary(written, new BinaryWriteParameters
        {
            MastersListContent = MastersListContentOption.NoCheck,
            MastersListOrdering = MastersListOrderingOption.NoCheck,
        });
        return written.ToArray();
    }
}
