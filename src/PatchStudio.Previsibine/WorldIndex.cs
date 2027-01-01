// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;

namespace PatchStudio.Previsibine;

/// <summary>A worldspace's persistent references by grid in plugin order, the terrain it takes from a parent, and its workshops.</summary>
internal sealed class WorldIndex
{
    public const float CellSize = 4096f;
    private readonly Dictionary<FormKey, IPlacedGetter> _persistent = [];
    private readonly ILookup<(int, int), IPlacedGetter> _persistentAt;
    private readonly Dictionary<(int, int), ILandscapeGetter> _parentLand = [];

    public WorldIndex(ILinkCache<IFallout4Mod, IFallout4ModGetter> links, IReadOnlyList<IFallout4ModGetter> mods, IWorldspaceGetter world, IReadOnlySet<FormKey> recipes, Func<IPlacedGetter, FormKey, bool> isIn)
    {
        World = world;
        var all = new Dictionary<FormKey, IPlacedObjectGetter>();
        foreach (var mod in mods)
        {
            var ws = mod.Worldspaces.FirstOrDefault(w => w.FormKey == world.FormKey);
            if (ws is null)
            {
                continue;
            }
            foreach (var placed in (ws.TopCell?.Persistent ?? []).Where(p => p is IPositionRotationGetter && isIn(p, ws.TopCell!.FormKey)))
            {
                _persistent[placed.FormKey] = placed;
            }
            foreach (var cell in Cells(ws).Prepend(ws.TopCell))
            {
                foreach (var p in (cell?.Persistent ?? []).Concat(cell?.Temporary ?? []).OfType<IPlacedObjectGetter>())
                {
                    all[p.FormKey] = p;
                }
            }
        }
        _persistentAt = _persistent.Values.ToLookup(p => ((IPositionRotationGetter)p).Position is var at ? (Grid(at.X), Grid(at.Y)) : default);
        Workshops = new WorkshopAreas(links, recipes, [.. all.Values]);
        var seen = new HashSet<FormKey> { world.FormKey };
        var at0 = world;
        while (at0.Parent is { } parent && parent.Flags.HasFlag(WorldspaceParent.Flag.UseLandData)
            && links.TryResolve<IWorldspaceGetter>(parent.Worldspace.FormKey, out var above) && seen.Add(above.FormKey))
        {
            at0 = above;
            var level = new Dictionary<(int, int), ILandscapeGetter>();
            foreach (var cell in mods.SelectMany(m => m.Worldspaces.Where(w => w.FormKey == above.FormKey)).SelectMany(Cells))
            {
                if (cell.Grid is { } g && cell.Landscape is { } land)
                {
                    level[(g.Point.X, g.Point.Y)] = land;
                }
            }
            foreach (var (key, land) in level)
            {
                _parentLand.TryAdd(key, land);
            }
        }
    }

    public IWorldspaceGetter World { get; }

    public WorkshopAreas Workshops { get; }

    public IEnumerable<IPlacedGetter> PersistentAt(int x, int y) => _persistentAt[(x, y)];

    public IPlacedGetter? Persistent(FormKey key) => _persistent.GetValueOrDefault(key);

    public ILandscapeGetter? ParentLandAt(int x, int y) => _parentLand.GetValueOrDefault((x, y));

    private static int Grid(float coordinate) => (int)MathF.Floor(coordinate / CellSize);

    public static IEnumerable<ICellGetter> Cells(IWorldspaceGetter ws) => ws.SubCells.SelectMany(b => b.Items).SelectMany(s => s.Items);
}
