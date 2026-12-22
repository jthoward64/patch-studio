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
    private readonly Dictionary<(int, int), List<(IPlacedGetter, ModKey)>> _persistent = [];
    private readonly Dictionary<(int, int), ILandscapeGetter> _parentLand = [];

    public WorldIndex(ILinkCache<IFallout4Mod, IFallout4ModGetter> links, IReadOnlyList<IFallout4ModGetter> mods, IWorldspaceGetter world, IReadOnlySet<FormKey> recipes)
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
            foreach (var placed in ws.TopCell?.Persistent ?? [])
            {
                if (placed is IPositionRotationGetter at)
                {
                    var key = (Grid(at.Position.X), Grid(at.Position.Y));
                    if (!_persistent.TryGetValue(key, out var list))
                    {
                        _persistent[key] = list = [];
                    }
                    list.Add((placed, mod.ModKey));
                }
            }
            foreach (var cell in Cells(ws).Prepend(ws.TopCell))
            {
                foreach (var p in (cell?.Persistent ?? []).Concat(cell?.Temporary ?? []).OfType<IPlacedObjectGetter>())
                {
                    all[p.FormKey] = p;
                }
            }
        }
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

    public IEnumerable<(IPlacedGetter Placed, ModKey Plugin)> PersistentAt(int x, int y) => _persistent.TryGetValue((x, y), out var list) ? list : [];

    public ILandscapeGetter? ParentLandAt(int x, int y) => _parentLand.GetValueOrDefault((x, y));

    private static int Grid(float coordinate) => (int)MathF.Floor(coordinate / CellSize);

    private static IEnumerable<ICellGetter> Cells(IWorldspaceGetter ws) => ws.SubCells.SelectMany(b => b.Items).SelectMany(s => s.Items);
}
