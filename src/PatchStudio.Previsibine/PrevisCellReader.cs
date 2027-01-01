// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Noggog;

namespace PatchStudio.Previsibine;

/// <summary>Fallout 4 cells as the load order resolves them, for a run.</summary>
/// <param name="mods">The load order.</param>
/// <param name="links">Its link cache.</param>
public sealed class PrevisCellReader(IReadOnlyList<IFallout4ModGetter> mods, ILinkCache<IFallout4Mod, IFallout4ModGetter> links)
{
    private readonly ILinkCache<IFallout4Mod, IFallout4ModGetter> _links = links;
    private static readonly Cell.TranslationMask OwnCell = new(defaultOn: true) { Persistent = false, Temporary = false, Landscape = false, NavigationMeshes = false };
    private static readonly Worldspace.TranslationMask OwnWorld = new(defaultOn: true) { SubCells = false, TopCell = false };
    private readonly IReadOnlyList<IFallout4ModGetter> _mods = mods;
    private readonly Lazy<Dictionary<FormKey, FormKey>> _movedTo = new(() => MovedTo(mods));
    private readonly Lazy<HashSet<FormKey>> _recipes = new(() => WorkshopAreas.Recipes(links));
    private readonly Dictionary<FormKey, WorldIndex> _worlds = [];
    private readonly Dictionary<FormKey, IReadOnlyList<PrevisPart>> _parts = [];

    /// <summary>The plugins whose forms a cell names.</summary>
    /// <param name="cell">The cell.</param>
    /// <exception cref="ArgumentException">The load order has no such cell.</exception>
    public PrevisNames Names(FormKey cell)
    {
        var named = new PluginsNamed(_mods[0].ModKey);
        var read = Read(cell, precombine: false, previs: false, named);
        var links = Winner(Versions(cell)).Record.DeepCopy(OwnCell).EnumerateFormLinks();
        if (read.Exterior is not null)
        {
            var world = new FormKey(ModKey.FromFileName(read.Exterior.WorldspacePlugin), read.Exterior.WorldspaceId & 0xFF_FFFF);
            links = links.Concat(_links.Resolve<IWorldspaceGetter>(world).DeepCopy(OwnWorld).EnumerateFormLinks());
        }
        named.All.UnionWith(links.Where(l => !l.IsNull).Select(l => l.FormKey.ModKey));
        return new(named.All, named.Written, named.Combined);
    }

    /// <summary>Whether any plugin's version of a cell lists references its previs shows, its XPRI.</summary>
    /// <param name="cell">The cell.</param>
    public bool ListsPhysics(FormKey cell) =>
        _links.ResolveAllContexts<ICell, ICellGetter>(cell).Any(c => !CellPlaces.IsPartial(c.Record) && c.Record.PhysicsReferences is { Count: > 0 });

    /// <summary>A cell's winning record and references.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="precombine">Whether its combined meshes are built again; a tome it had no longer fits them.</param>
    /// <param name="previs">Whether its tome is built again; neither is only read, for a cluster beside it.</param>
    /// <param name="numbers">What its form ids are numbered by.</param>
    /// <exception cref="ArgumentException">The load order has no such cell, or a form the run writes whatever it builds is of a plugin without a number.</exception>
    public PrevisCell Read(FormKey cell, bool precombine, bool previs, PrevisNumbers numbers) => Read(cell, precombine, previs, (IFormNumbers)numbers);

    private PrevisCell Read(FormKey cell, bool precombine, bool previs, IFormNumbers ids)
    {
        var contexts = Versions(cell);
        var won = Winner(contexts);
        var winner = won.Record;
        var world = winner.Grid is null ? null : World(won);
        var refs = new Dictionary<FormKey, IPlacedGetter>();
        foreach (var placed in Enumerable.Reverse(contexts).SelectMany(c => c.Record.Persistent.Concat(c.Record.Temporary)).Where(p => IsIn(p, cell))
            .Concat(world is not null && winner.Grid is { } grid ? world.PersistentAt(grid.Point.X, grid.Point.Y) : []))
        {
            refs[placed.FormKey] = placed;
        }
        var workshops = world?.Workshops ?? new WorkshopAreas(_links, _recipes.Value, [.. refs.Values.OfType<IPlacedObjectGetter>()]);
        IPlacedGetter? Find(FormKey key) => refs.GetValueOrDefault(key) ?? world?.Persistent(key);
        return new PrevisCell(
            ids.Of(cell), cell.ModKey.FileName, world is null ? null : Exterior(winner, contexts.Select(c => c.Record), world, ids),
            world is null ? [.. refs.Values.Where(r => !r.IsDeleted).Select(r => Marker(r, ids)).OfType<PrevisMarker>()] : [],
            [.. refs.Values.Select(r => Ref(r, workshops, Find, ids)).OfType<PrevisRef>()],
            [.. Physics(winner, refs).Select(ids.Of)],
            [.. winner.CombinedMeshes ?? []], precombine, previs);
    }

    private List<IModContext<IFallout4Mod, IFallout4ModGetter, ICell, ICellGetter>> Versions(FormKey cell) =>
        _links.ResolveAllContexts<ICell, ICellGetter>(cell).ToList() is { Count: > 0 } versions ? versions : throw new ArgumentException($"no cell {cell}", nameof(cell));

    private static IModContext<IFallout4Mod, IFallout4ModGetter, ICell, ICellGetter> Winner(List<IModContext<IFallout4Mod, IFallout4ModGetter, ICell, ICellGetter>> versions) =>
        versions.FirstOrDefault(v => !CellPlaces.IsPartial(v.Record)) ?? versions[0];

    // by the last plugin that overrides each reference
    private static Dictionary<FormKey, FormKey> MovedTo(IReadOnlyList<IFallout4ModGetter> mods)
    {
        var moved = new Dictionary<FormKey, FormKey>();
        foreach (var (placed, cell) in mods.Skip(1).AsParallel().AsOrdered()
            .Select(m => CellPlaces.In(m).SelectMany(c => c.Persistent.Concat(c.Temporary).Select(p => p.FormKey).Where(p => p.ModKey != m.ModKey).Select(p => (p, c.FormKey))).ToList())
            .AsSequential().SelectMany(m => m))
        {
            moved[placed] = cell;
        }
        return moved;
    }

    private bool IsIn(IPlacedGetter placed, FormKey cell) => !_movedTo.Value.TryGetValue(placed.FormKey, out var at) || at == cell;

    // pvb can write these ids by the load order in place of the masters, which leaves only their low 24 bits certain
    private static IEnumerable<FormKey> Physics(ICellGetter cell, Dictionary<FormKey, IPlacedGetter> refs)
    {
        List<FormKey> listed = [.. (cell.PhysicsReferences ?? []).Select(r => r.FormKey).Where(k => !k.IsNull)];
        if (listed.TrueForAll(refs.ContainsKey))
        {
            return listed;
        }
        var byId = refs.Keys.ToLookup(k => k.ID);
        return listed.SelectMany(k => refs.ContainsKey(k) ? [k] : byId[k.ID]).Distinct();
    }

    private WorldIndex World(IModContext<IFallout4Mod, IFallout4ModGetter, ICell, ICellGetter> context)
    {
        var key = CellPlaces.WorldOf(context) ?? throw new ArgumentException($"{context.Record.FormKey} has a grid and no worldspace");
        if (!_worlds.TryGetValue(key, out var index))
        {
            _worlds[key] = index = new WorldIndex(_links, _mods, _links.Resolve<IWorldspaceGetter>(key), _recipes.Value, IsIn);
        }
        return index;
    }

    private PrevisExterior Exterior(ICellGetter winner, IEnumerable<ICellGetter> versions, WorldIndex world, IFormNumbers ids)
    {
        var grid = winner.Grid!.Point;
        var own = versions.Select(c => c.Landscape).FirstOrDefault(l => l is not null);
        var land = world.World.Flags.HasFlag(Worldspace.Flag.NoLandscape) ? null : own ?? world.ParentLandAt(grid.X, grid.Y);
        PrevisLand? terrain = null;
        if (land?.VertexHeightMap is { } vhgt)
        {
            var map = vhgt.HeightMap;
            var deltas = new sbyte[map.Width * map.Height];
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    deltas[(y * map.Width) + x] = map[x, y];
                }
            }
            terrain = new PrevisLand(ids.Of(own?.FormKey ?? winner.FormKey), vhgt.Offset, deltas);
        }
        var key = world.World.FormKey;
        return new PrevisExterior(ids.Of(key), key.ModKey.FileName, grid.X, grid.Y, terrain, world.World.LandDefaults?.DefaultLandHeight ?? 0, OcclusionThreshold.Of(winner, key, _links));
    }

    private PrevisMarker? Marker(IPlacedGetter placed, IFormNumbers ids)
    {
        if (placed is not IPlacedObjectGetter { Primitive: { } primitive } marker
            || !_links.TryResolve<IStaticGetter>(marker.Base.FormKey, out var kind) || kind.EditorID is not ("RoomMarker" or "PortalMarker"))
        {
            return null;
        }
        var box = primitive.Bounds / 2;
        return new PrevisMarker(
            ids.Of(marker.FormKey), kind.EditorID == "PortalMarker", (marker.Unknown & 1) != 0, V(marker.Position), V(marker.Rotation),
            marker.Scale ?? 1f, V(box), [.. marker.LinkedRooms.Select(l => ids.Read(l.FormKey))]);
    }

    private PrevisRef? Ref(IPlacedGetter placed, WorkshopAreas workshops, Func<FormKey, IPlacedGetter?> find, IFormNumbers ids)
    {
        var baseLink = BaseOf(placed);
        IMajorRecordGetter? baseRecord = null;
        if (baseLink is { IsNull: false })
        {
            _links.TryResolve(baseLink.FormKey, baseLink.Type, out baseRecord);
        }
        var model = (baseRecord as IModeledGetter)?.Model;
        if (model?.File?.GivenPath is not { Length: > 0 } path)
        {
            return null;
        }
        var po = placed as IPlacedObjectGetter;
        var swapKey = po?.MaterialSwap is { IsNull: false } own ? own.FormKey : model.MaterialSwap is { IsNull: false } inherited ? inherited.FormKey : (FormKey?)null;
        var swap = Swap(swapKey);
        var kind = baseRecord switch
        {
            IStaticGetter => PrevisBaseKind.Static,
            IStaticCollectionGetter => PrevisBaseKind.StaticCollection,
            IFurnitureGetter => PrevisBaseKind.Furniture,
            IDoorGetter => PrevisBaseKind.Door,
            _ => PrevisBaseKind.Other,
        };
        Vector2? leaf = kind == PrevisBaseKind.StaticCollection ? null
            : baseRecord is IStaticGetter st && (st.LeafAmplitude, st.LeafFrequency) != (0f, 0f) ? new Vector2(st.LeafAmplitude, st.LeafFrequency) : Vector2.One;
        var bounds = (baseRecord as IObjectBoundedGetter)?.ObjectBounds;
        var at = placed as IPositionRotationGetter;
        var facts = PrevisFacts.None;
        if (EnableParentOf(placed) is not null)
        {
            facts |= PrevisFacts.EnableParent;
        }
        if (po is not null)
        {
            facts |= (po.AttachRef.IsNull ? 0 : PrevisFacts.Attach) | (po.Emittance.IsNull ? 0 : PrevisFacts.Emittance)
                | (po.LocationRefTypes is { Count: > 0 } ? PrevisFacts.LocationRefType : 0) | (po.VirtualMachineAdapter is null ? 0 : PrevisFacts.Scripted)
                | (kind == PrevisBaseKind.Door && po.TeleportDestination is not null ? PrevisFacts.LoadDoor : 0);
        }
        if (workshops.Excludes(placed, baseLink?.FormKey))
        {
            facts |= PrevisFacts.Workshop;
        }
        var read = new PrevisRef(
            0, kind, path, swap, model.ColorRemappingIndex, leaf,
            at is null ? Vector3.Zero : V(at.Position), at is null ? Vector3.Zero : V(at.Rotation), ScaleOf(placed) ?? 1f,
            bounds is null ? null : new PrevisBounds(new Vector3(bounds.First.X, bounds.First.Y, bounds.First.Z), new Vector3(bounds.Second.X, bounds.Second.Y, bounds.Second.Z)),
            (uint)placed.MajorRecordFlagsRaw, (uint)(baseRecord?.MajorRecordFlagsRaw ?? 0), facts,
            [.. (po?.LinkedReferences ?? []).Where(l => !l.KeywordOrReference.IsNull || !IsScenery(find(l.Reference.FormKey))).Select(l => ids.Read(l.KeywordOrReference.FormKey))],
            po is null ? 0 : ids.Read(po.MultiBoundReference.FormKey))
        {
            Parts = baseRecord is IStaticCollectionGetter collection ? Parts(collection) : [],
            AlphaCutoff = po?.Alpha?.Cutoff,
        };
        return read with { FormId = ids.Reference(placed.FormKey, NativeInput.IsCombinable(read)) };
    }

    // a static that nothing switches, moves or follows links from; a marker (0x800000) only as a building's distant model (0x8000)
    private bool IsScenery(IPlacedGetter? placed) =>
        placed is IPlacedObjectGetter { VirtualMachineAdapter: null, EnableParent: null, LocationRefTypes: null or { Count: 0 }, LinkedReferences.Count: 0, IsDeleted: false } o
        && (o.MajorRecordFlagsRaw & 0x800) == 0
        && _links.TryResolve(o.Base.FormKey, o.Base.Type, out var made) && made is IStaticGetter or IStaticCollectionGetter
        && made is IModeledGetter { Model.File.GivenPath.Length: > 0 } && (made.MajorRecordFlagsRaw & 0x80_8000) != 0x80_0000;

    private IReadOnlyList<PrevisSubstitution> Swap(FormKey? key) => key is { } k && _links.TryResolve<IMaterialSwapGetter>(k, out var swap)
        ? [.. (swap.Substitutions ?? []).Where(x => !string.IsNullOrEmpty(x.OriginalMaterial) && !string.IsNullOrEmpty(x.ReplacementMaterial))
            .Select(x => new PrevisSubstitution(x.OriginalMaterial!, x.ReplacementMaterial!, x.ColorRemappingIndex))]
        : [];

    private IReadOnlyList<PrevisPart> Parts(IStaticCollectionGetter collection)
    {
        if (!_parts.TryGetValue(collection.FormKey, out var parts))
        {
            var read = collection.Parts.Select(Part).ToList();
            _parts[collection.FormKey] = parts = read.Contains(null) ? [] : [.. read.OfType<PrevisPart>()];
        }
        return parts;
    }

    private PrevisPart? Part(IStaticPartGetter part) =>
        _links.TryResolve(part.Static.FormKey, part.Static.Type, out var made) && made is IModeledGetter { Model: { } model } && model.File?.GivenPath is { Length: > 0 } path
            ? new PrevisPart(path, Swap(model.MaterialSwap.IsNull ? null : model.MaterialSwap.FormKey), model.ColorRemappingIndex,
                [.. (part.Placements ?? []).Select(p => new PrevisPlacement(V(p.Position), V(p.Rotation), p.Scale))])
            : null;

    private static Vector3 V(P3Float v) => new(v.X, v.Y, v.Z);

    private static IFormLinkGetter? BaseOf(IPlacedGetter placed) => placed switch
    {
        IPlacedObjectGetter o => o.Base,
        IPlacedNpcGetter n => n.Base,
        IPlacedHazardGetter h => h.Hazard,
        IPlacedArrowGetter a => a.Projectile,
        IPlacedBeamGetter b => b.Projectile,
        IPlacedFlameGetter f => f.Projectile,
        IPlacedConeGetter c => c.Projectile,
        IPlacedBarrierGetter b => b.Projectile,
        IPlacedTrapGetter t => t.Projectile,
        IPlacedMissileGetter m => m.Projectile,
        _ => null,
    };

    private static float? ScaleOf(IPlacedGetter placed) => placed switch
    {
        IPlacedObjectGetter o => o.Scale,
        IPlacedNpcGetter n => n.Scale,
        IAPlacedTrapGetter t => t.Scale,
        _ => null,
    };

    private static IEnableParentGetter? EnableParentOf(IPlacedGetter placed) => placed switch
    {
        IPlacedObjectGetter o => o.EnableParent,
        IPlacedNpcGetter n => n.EnableParent,
        IAPlacedTrapGetter t => t.EnableParent,
        _ => null,
    };
}
