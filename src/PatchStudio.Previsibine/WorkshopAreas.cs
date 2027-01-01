// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Cache;

namespace PatchStudio.Previsibine;

/// <summary>Workshop scrap areas as Fallout4.exe's TESObjectREFR::CanCollectObject tests them: a reference whose base a COBJ
/// creates is not precombined inside a workbench's linked primitives, or near a workbench with none. A primitive that starts
/// disabled counts, as a quest can enable it.</summary>
internal sealed class WorkshopAreas
{
    // fItemPlacementRadius:Workshop
    private const float Radius = 5000f;
    private readonly IReadOnlySet<FormKey> _recipes;
    private readonly List<(IPlacedObjectGetter Bench, List<IPlacedObjectGetter> Areas)> _benches = [];

    /// <param name="links">The load order's links.</param>
    /// <param name="recipes">What COBJs create, form lists opened.</param>
    /// <param name="candidates">The placed objects workbenches and their areas are found among.</param>
    public WorkshopAreas(ILinkCache links, IReadOnlySet<FormKey> recipes, IReadOnlyList<IPlacedObjectGetter> candidates)
    {
        _recipes = recipes;
        var workshop = DefaultKeyword(links, "Workshop");
        var primitive = DefaultKeyword(links, "WorkshopLinkedPrimitiveKeyword");
        foreach (var r in candidates)
        {
            if (workshop is { } k && links.TryResolve(r.Base.FormKey, r.Base.Type, out var b)
                && b is IKeywordedGetter<IKeywordGetter> kw && (kw.Keywords ?? []).Any(x => x.FormKey == k))
            {
                var areas = candidates.Where(x => x.Primitive is not null
                    && (x.LinkedReferences ?? []).Any(l => l.Reference.FormKey == r.FormKey && l.KeywordOrReference.FormKey == primitive)).ToList();
                _benches.Add((r, areas));
            }
        }
    }

    /// <summary>What the winning COBJs create, with the items of a form list one creates.</summary>
    public static HashSet<FormKey> Recipes(ILinkCache<IFallout4Mod, IFallout4ModGetter> links)
    {
        var recipes = new HashSet<FormKey>();
        foreach (var cobj in links.PriorityOrder.WinningOverrides<IConstructibleObjectGetter>())
        {
            if (cobj.IsDeleted || cobj.CreatedObject is not { IsNull: false } made)
            {
                continue;
            }
            recipes.Add(made.FormKey);
            if (links.TryResolve<IFormListGetter>(made.FormKey, out var list))
            {
                recipes.UnionWith(list.Items.Select(i => i.FormKey));
            }
        }
        return recipes;
    }

    public bool Excludes(IPlacedGetter placed, FormKey? baseKey)
    {
        if (baseKey is not { } b || !_recipes.Contains(b) || placed is not IPositionRotationGetter at)
        {
            return false;
        }
        var p = (X: (double)at.Position.X, Y: (double)at.Position.Y, Z: at.Position.Z + 3.0);
        foreach (var (bench, areas) in _benches)
        {
            if (areas.Count == 0)
            {
                var (dx, dy, dz) = (p.X - bench.Position.X, p.Y - bench.Position.Y, p.Z - bench.Position.Z);
                if ((dx * dx) + (dy * dy) + (dz * dz) <= Radius * Radius)
                {
                    return true;
                }
                continue;
            }
            if (areas.Any(x => Inside(x, p)))
            {
                return true;
            }
        }
        return false;
    }

    private static FormKey? DefaultKeyword(ILinkCache links, string editorId) =>
        links.TryResolve<IDefaultObjectGetter>(editorId, out var d) && d.Object is { IsNull: false } o ? o.FormKey : null;

    private static bool Inside(IPlacedObjectGetter x, (double X, double Y, double Z) p)
    {
        var m = Rotations.Of(x.Rotation);
        var scale = x.Scale ?? 1f;
        double[] d = [p.X - x.Position.X, p.Y - x.Position.Y, p.Z - x.Position.Z];
        var l = new double[3];
        for (var k = 0; k < 3; k++)
        {
            l[k] = ((m[0][k] * d[0]) + (m[1][k] * d[1]) + (m[2][k] * d[2])) / scale;
        }
        // XPRM bounds are full extents
        var e = x.Primitive!.Bounds / 2;
        return (int)x.Primitive.Type switch
        {
            1 => Math.Abs(l[0]) <= e.X && Math.Abs(l[1]) <= e.Y && Math.Abs(l[2]) <= e.Z,
            2 or 5 => (l[0] * l[0]) + (l[1] * l[1]) + (l[2] * l[2]) < e.X * e.X,
            3 => Math.Abs(l[0]) <= e.X && Math.Abs(l[1]) <= 1 && Math.Abs(l[2]) <= e.Z,
            _ => false,
        };
    }
}
