// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Archives;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records.Previs;

/// <summary>Reads what the precombine rules judge from a Fallout 4 load order, opening each active plugin twice: once for its cells and bases, once for
/// the references cells combine.</summary>
internal static class PrevisScan
{
    private const uint NoPreVis = 0x80;
    private const uint Partial = 0x4000;
    private const uint Persistent = 0x400;
    private const uint Disabled = 0x800;
    private const uint Uncombinable = 0x400000;
    private static readonly FormKey MultirefLod = new(ModKey.FromFileName("Fallout4.esm"), 0x195411);

    /// <summary>The faults in the load order's precombined meshes; none on another game. A plugin that cannot be read is left out.</summary>
    /// <param name="data">The modlist's data.</param>
    public static IReadOnlyList<PrevisFault> Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Source.Release.ToCategory() != GameCategory.Fallout4)
        {
            return [];
        }
        var reader = new PluginReader(data);
        var active = data.LoadOrder.Active.Select(p => p.ModKey).ToList();
        var firsts = Each(active, plugin => First(data, reader, plugin));
        var cells = firsts.SelectMany(f => f.Read.Cells)
            .GroupBy(c => c.Cell)
            .Select(g => new PrevisCell(g.Key, g.First().World, g.First().Grid, [.. g.Select(c => c.Version)]))
            .ToList();
        HashSet<FormKey> wanted = [.. cells.SelectMany(c => c.Versions).SelectMany(v => v.References).Select(r => r.Reference), .. cells.SelectMany(PrevisTomeRules.FromBelow)];
        HashSet<FormKey> overridden = [.. firsts.SelectMany(f => f.Read.Overridden)];
        HashSet<FormKey> shown = [.. cells.SelectMany(c => c.Versions[^1].Previs)];
        var plugins = Indexed(firsts.Select(f => (f.Plugin, f.Read.Plugin)));
        var official = data.LoadOrder.Official.ToHashSet();
        var known = PrevisUncombined.Known(cells, plugins);
        var seconds = Each(active, plugin => Second(
            reader, plugin, wanted, overridden, shown, (cell, adder) => known.TryGetValue(cell, out var makers) && !official.Contains(adder) && !makers.Contains(adder)));
        var comparison = OverrideComparison.For(data.Source.Release);
        using var opened = new OpenedPlugins(reader);
        var references = seconds.SelectMany(s => s.Read.References).GroupBy(r => r.Reference)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PrevisReferenceVersion>)[.. g.Select(r => r.Version)]);
        var stems = active.GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var load = new PrevisLoad(
            cells,
            references,
            firsts.SelectMany(f => f.Read.Combinable).ToHashSet(),
            seconds.SelectMany(s => s.Read.Bases).GroupBy(b => b.Base).ToDictionary(g => g.Key, g => (IReadOnlyList<PrevisBaseVersion>)[.. g.Select(b => b.Version)]),
            plugins,
            official,
            seconds.SelectMany(s => s.Read.Shown.Select(r => (r.Reference, r.Deleted, s.Plugin))).GroupBy(r => r.Reference).Select(g => g.Last()).Where(r => r.Deleted)
                .ToDictionary(r => r.Reference, r => r.Plugin),
            path => File(data, stems, path),
            (reference, plugin) => opened.Same(comparison, reference, references[reference][0].Plugin, plugin))
        {
            Added = [.. seconds.SelectMany(s => s.Read.Added)],
        };
        return PrevisRules.Of(load);
    }

    private static Dictionary<ModKey, PrevisPlugin> Indexed(IEnumerable<(ModKey Key, PrevisPlugin Plugin)> plugins)
    {
        var next = 0;
        return plugins.ToDictionary(p => p.Key, p => p.Plugin.Light ? p.Plugin : p.Plugin with { Index = next++ });
    }

    private static List<(ModKey Plugin, T Read)> Each<T>(List<ModKey> active, Func<ModKey, T> read)
        where T : class =>
        [
            .. active.Select((p, i) => (p, i)).AsParallel()
                .Select(x => (x.p, x.i, Read: Untrusted.Try(() => read(x.p))))
                .Where(x => x.Read is not null)
                .OrderBy(x => x.i)
                .Select(x => (x.p, x.Read!)),
        ];

    private sealed record FirstRead(
        PrevisPlugin Plugin, List<(FormKey Cell, FormKey? World, P2Int? Grid, PrevisCellVersion Version)> Cells, List<FormKey> Combinable, List<FormKey> Overridden);

    private static FirstRead First(GameData data, PluginReader reader, ModKey plugin)
    {
        using var opened = reader.Open(plugin);
        var mod = (IFallout4ModGetter)opened;
        var header = new PrevisPlugin(
            plugin.Type != ModType.Plugin || mod.ModHeader.Flags.HasFlag(Fallout4ModHeader.HeaderFlag.Master), mod.ModHeader.Flags.HasFlag(Fallout4ModHeader.HeaderFlag.Small),
            [.. mod.ModHeader.MasterReferences.Select(m => m.Master)],
            data.TryGet(plugin.FileName, out var file) ? file.Installed.Layer.Root : null);
        List<(FormKey, FormKey?, P2Int?, PrevisCellVersion)> cells = [.. Cells(mod).Select(c => (c.Cell.FormKey, c.World, c.World is null ? null : c.Cell.Grid?.Point, Version(plugin, c.Cell)))];
        List<FormKey> combinable = [.. mod.Statics.Select(s => s.FormKey), .. mod.StaticCollections.Select(s => s.FormKey)];
        return new(header, cells, combinable, [.. combinable.Where(k => k.ModKey != plugin)]);
    }

    private static PrevisCellVersion Version(ModKey plugin, ICellGetter cell) => new(
        plugin, (cell.MajorRecordFlagsRaw & Partial) != 0, (cell.MajorRecordFlagsRaw & NoPreVis) != 0, cell.PreCombinedFilesTimestamp ?? 0,
        cell.PreVisFilesTimestamp ?? 0, cell.CombinedMeshes is not null || cell.CombinedMeshReferences is not null, [.. cell.CombinedMeshes ?? []],
        [.. (cell.CombinedMeshReferences ?? []).Select(r => (r.Reference.FormKey, r.CombinedMesh))],
        cell.Landscape is { } land ? new PrevisLand(land.FormKey, Date(land)) : null, [.. (cell.PhysicsReferences ?? []).Select(r => r.FormKey)],
        cell.InPreVisFileOf.IsNull ? null : cell.InPreVisFileOf.FormKey);

    private sealed record SecondRead(List<(FormKey Reference, PrevisReferenceVersion Version)> References, List<(FormKey Base, PrevisBaseVersion Version)> Bases, List<(FormKey Reference, bool Deleted)> Shown,
        List<PrevisAdded> Added);

    private static SecondRead Second(PluginReader reader, ModKey plugin, HashSet<FormKey> wanted, HashSet<FormKey> overridden, HashSet<FormKey> shown,
        Func<FormKey, ModKey, bool> added)
    {
        using var opened = reader.Open(plugin);
        var mod = (IFallout4ModGetter)opened;
        List<(FormKey, PrevisReferenceVersion)> references = [];
        List<(FormKey, bool)> overrides = [];
        List<PrevisAdded> adds = [];
        foreach (var (cell, _) in Cells(mod))
        {
            overrides.AddRange(cell.Persistent.Concat(cell.Temporary).Where(p => p.FormKey.ModKey != plugin && shown.Contains(p.FormKey)).Select(p => (p.FormKey, p.IsDeleted)));
            adds.AddRange(cell.Persistent.Concat(cell.Temporary).OfType<IPlacedObjectGetter>().Where(p => added(cell.FormKey, p.FormKey.ModKey))
                .Select(p => new PrevisAdded(p.FormKey, cell.FormKey, p.Base.FormKey, !p.IsDeleted && (p.MajorRecordFlagsRaw & (Disabled | Persistent | Uncombinable)) == 0 && Ties(p) == 0)));
            foreach (var placed in cell.Persistent.Concat(cell.Temporary).OfType<IPlacedObjectGetter>().Where(p => wanted.Contains(p.FormKey)))
            {
                references.Add((placed.FormKey, new(
                    plugin, cell.FormKey, Date(placed), placed.IsDeleted, (placed.MajorRecordFlagsRaw & Disabled) != 0, (placed.MajorRecordFlagsRaw & Persistent) != 0,
                    placed.Position, placed.Rotation, placed.Scale ?? 1f, placed.Base.FormKey, Ties(placed))));
            }
        }
        List<(FormKey, PrevisBaseVersion)> bases =
        [
            .. mod.Statics.Where(s => overridden.Contains(s.FormKey)).Select(s => (s.FormKey, new PrevisBaseVersion(plugin, s.Model?.File, Date(s)))),
            .. mod.StaticCollections.Where(s => overridden.Contains(s.FormKey)).Select(s => (s.FormKey, new PrevisBaseVersion(plugin, s.Model?.File, Date(s)))),
        ];
        return new(references, bases, overrides, adds);
    }

    private static IEnumerable<(ICellGetter Cell, FormKey? World)> Cells(IFallout4ModGetter mod)
    {
        foreach (var cell in mod.Cells.Records.SelectMany(b => b.SubBlocks).SelectMany(s => s.Cells))
        {
            yield return (cell, null);
        }
        foreach (var world in mod.Worldspaces)
        {
            if (world.TopCell is { } top)
            {
                yield return (top, world.FormKey);
            }
            foreach (var cell in world.SubCells.SelectMany(b => b.Items).SelectMany(s => s.Items))
            {
                yield return (cell, world.FormKey);
            }
        }
    }

    private static PrevisTies Ties(IPlacedObjectGetter placed) =>
        (placed.EnableParent is null ? 0 : PrevisTies.EnableParent)
        | (placed.AttachRef.IsNull ? 0 : PrevisTies.AttachRef)
        | (placed.Emittance.IsNull ? 0 : PrevisTies.Emittance)
        | (placed.LocationRefTypes is { Count: > 0 } ? PrevisTies.LocationRefType : 0)
        | (placed.VirtualMachineAdapter is null ? 0 : PrevisTies.Script)
        | (placed.LinkedReferences.Any(l => l.KeywordOrReference.FormKey != MultirefLod) ? PrevisTies.Link : 0);

    private static ushort Date(IMajorRecordGetter record) => (ushort)(record.VersionControl & 0xFFFF);

    private static PrevisMeshFile? File(GameData data, Dictionary<string, ModKey> stems, string path) =>
        !data.TryGet(path, out var file) ? null
        : data.LoosePath(path) is not null ? new PrevisMeshFile(true, [], file.Installed.Layer.Root)
        : new PrevisMeshFile(false, [.. ArchiveNames.Plugins(file.Installed.Path).Where(stems.ContainsKey).Select(n => stems[n])], file.Installed.Layer.Root);

    // plugins opened to compare a reference with its master, each indexed once, closed with the scan
    private sealed class OpenedPlugins(PluginReader reader) : IDisposable
    {
        private readonly ConcurrentDictionary<ModKey, Lazy<(IDisposable Mod, ILinkCache Links)?>> _opened = [];

        public bool Same(OverrideComparison comparison, FormKey reference, ModKey master, ModKey plugin) =>
            Resolve(master, reference) is { } a && Resolve(plugin, reference) is { } b && comparison.Same(a, b);

        private IPlacedObjectGetter? Resolve(ModKey plugin, FormKey reference) =>
            _opened.GetOrAdd(plugin, p => new(() => Untrusted.Run(() => Open(p)).TryGet(out var o, out _) ? o : null)).Value is { } o
            && o.Links.TryResolve<IPlacedObjectGetter>(reference, out var found)
                ? found
                : null;

        private (IDisposable, ILinkCache) Open(ModKey plugin)
        {
            var mod = reader.Open(plugin);
            return (mod, ((IFallout4ModGetter)mod).ToImmutableLinkCache());
        }

        public void Dispose()
        {
            foreach (var opened in _opened.Values.Where(o => o.IsValueCreated))
            {
                opened.Value?.Mod.Dispose();
            }
        }
    }
}
