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
    private readonly Lazy<HashSet<FormKey>> _recipes = new(() => WorkshopAreas.Recipes(links));
    private readonly Dictionary<FormKey, WorldIndex> _worlds = [];

    /// <summary>The plugins whose forms a cell's read and its written override name: its own, its worldspace's, those of its references, markers and
    /// terrain, and those the winning cell and worldspace link to.</summary>
    /// <param name="cell">The cell.</param>
    /// <exception cref="ArgumentException">The load order has no such cell.</exception>
    public IReadOnlySet<ModKey> Plugins(FormKey cell)
    {
        var named = new PluginsNamed();
        var read = Read(cell, precombine: false, previs: false, named);
        named.Plugins.Add(cell.ModKey);
        var links = _links.Resolve<ICellGetter>(cell).DeepCopy(OwnCell).EnumerateFormLinks();
        if (read.Exterior is not null)
        {
            var world = new FormKey(ModKey.FromFileName(read.Exterior.WorldspacePlugin), read.Exterior.WorldspaceId);
            named.Plugins.Add(world.ModKey);
            links = links.Concat(_links.Resolve<IWorldspaceGetter>(world).DeepCopy(OwnWorld).EnumerateFormLinks());
        }
        named.Plugins.UnionWith(links.Where(l => !l.IsNull).Select(l => l.FormKey.ModKey));
        return named.Plugins;
    }

    /// <summary>Whether any plugin's version of a cell lists references its previs shows, its XPRI.</summary>
    /// <param name="cell">The cell.</param>
    public bool ListsPhysics(FormKey cell) =>
        _links.ResolveAllContexts<ICell, ICellGetter>(cell).Any(c => c.Record.PhysicsReferences is { Count: > 0 });

    /// <summary>A cell's winning record and references.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="precombine">Whether its combined meshes are built again; a tome it had no longer fits them.</param>
    /// <param name="previs">Whether its tome is built again; neither is only read, for a cluster beside it.</param>
    /// <param name="numbers">What its form ids are numbered by.</param>
    /// <exception cref="ArgumentException">The load order has no such cell, or it names a form of a plugin outside them.</exception>
    public PrevisCell Read(FormKey cell, bool precombine, bool previs, PrevisNumbers numbers) => Read(cell, precombine, previs, (IFormNumbers)numbers);

    private PrevisCell Read(FormKey cell, bool precombine, bool previs, IFormNumbers ids)
    {
        var contexts = _links.ResolveAllContexts<ICell, ICellGetter>(cell).ToList();
        if (contexts.Count == 0)
        {
            throw new ArgumentException($"no cell {cell}", nameof(cell));
        }
        var winner = contexts[0].Record;
        var world = winner.Grid is null ? null : World(contexts[0]);
        var refs = new Dictionary<FormKey, IPlacedGetter>();
        foreach (var ctx in Enumerable.Reverse(contexts))
        {
            foreach (var placed in ctx.Record.Persistent.Concat(ctx.Record.Temporary))
            {
                refs[placed.FormKey] = placed;
            }
        }
        if (world is not null && winner.Grid is { } grid)
        {
            foreach (var (placed, _) in world.PersistentAt(grid.Point.X, grid.Point.Y))
            {
                refs[placed.FormKey] = placed;
            }
        }
        var workshops = world?.Workshops ?? new WorkshopAreas(_links, _recipes.Value, [.. refs.Values.OfType<IPlacedObjectGetter>()]);
        return new PrevisCell(
            ids.Of(cell), cell.ModKey.FileName, world is null ? null : Exterior(contexts.Select(c => c.Record), world, ids),
            [.. refs.Values.Select(r => Marker(r, ids)).OfType<PrevisMarker>()],
            [.. refs.Values.Select(r => Ref(r, workshops, ids)).OfType<PrevisRef>()],
            [.. (winner.PhysicsReferences ?? []).Select(r => ids.Of(r.FormKey))],
            [.. winner.CombinedMeshes ?? []], precombine, previs);
    }

    private WorldIndex World(IModContext<IFallout4Mod, IFallout4ModGetter, ICell, ICellGetter> context)
    {
        var key = CellPlaces.WorldOf(context) ?? throw new ArgumentException($"{context.Record.FormKey} has a grid and no worldspace");
        if (!_worlds.TryGetValue(key, out var index))
        {
            _worlds[key] = index = new WorldIndex(_links, _mods, _links.Resolve<IWorldspaceGetter>(key), _recipes.Value);
        }
        return index;
    }

    private static PrevisExterior Exterior(IEnumerable<ICellGetter> versions, WorldIndex world, IFormNumbers ids)
    {
        var all = versions.ToList();
        var grid = all[0].Grid!.Point;
        var own = all.Select(c => c.Landscape).FirstOrDefault(l => l is not null);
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
            terrain = new PrevisLand(ids.Of(own?.FormKey ?? all[0].FormKey), vhgt.Offset, deltas);
        }
        var key = world.World.FormKey;
        return new PrevisExterior(ids.Of(key), key.ModKey.FileName, grid.X, grid.Y, terrain, world.World.LandDefaults?.DefaultLandHeight ?? 0);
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
            marker.Scale ?? 1f, V(box), [.. marker.LinkedRooms.Select(l => ids.Of(l.FormKey))]);
    }

    private PrevisRef? Ref(IPlacedGetter placed, WorkshopAreas workshops, IFormNumbers ids)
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
        IReadOnlyList<PrevisSubstitution> swap = swapKey is { } k && _links.TryResolve<IMaterialSwapGetter>(k, out var s)
            ? [.. (s.Substitutions ?? []).Where(x => !string.IsNullOrEmpty(x.OriginalMaterial) && !string.IsNullOrEmpty(x.ReplacementMaterial))
                .Select(x => new PrevisSubstitution(x.OriginalMaterial!, x.ReplacementMaterial!, x.ColorRemappingIndex))]
            : [];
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
        return new PrevisRef(
            ids.Of(placed.FormKey), kind, path, swap, model.ColorRemappingIndex, leaf,
            at is null ? Vector3.Zero : V(at.Position), at is null ? Vector3.Zero : V(at.Rotation), ScaleOf(placed) ?? 1f,
            bounds is null ? null : new PrevisBounds(new Vector3(bounds.First.X, bounds.First.Y, bounds.First.Z), new Vector3(bounds.Second.X, bounds.Second.Y, bounds.Second.Z)),
            (uint)placed.MajorRecordFlagsRaw, (uint)(baseRecord?.MajorRecordFlagsRaw ?? 0), facts,
            [.. (po?.LinkedReferences ?? []).Select(l => l.KeywordOrReference.IsNull ? 0 : ids.Of(l.KeywordOrReference.FormKey))],
            po is null || po.MultiBoundReference.IsNull ? 0 : ids.Of(po.MultiBoundReference.FormKey));
    }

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
