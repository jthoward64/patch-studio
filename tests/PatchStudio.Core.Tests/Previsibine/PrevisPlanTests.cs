// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Previsibine;
using Shouldly;

namespace PatchStudio.Core.Tests.Previsibine;

/// <summary>Which cells a run reads for the cells asked for, and what it builds of each.</summary>
public sealed class PrevisPlanTests
{
    private static readonly ModKey Gone = ModKey.FromFileName("Gone.esp");
    private static readonly ModKey Lost = ModKey.FromFileName("Lost.esp");
    private static readonly ModKey Master = ModKey.FromFileName("Master.esm");
    private static readonly FormKey World = new(Master, 0x100);
    private static readonly FormKey Other = new(Master, 0x200);
    private readonly Dictionary<FormKey, PrevisPlace?> _places = [];
    private readonly Dictionary<FormKey, PrevisLimits> _limits = [];
    private uint _next = 0x1000;

    [Fact]
    public void AnInteriorIsBuiltAlone()
    {
        var hall = Cell(null);
        Grid(World, -4, 4);

        PrevisPlan.Of([hall], _places, _limits, _ => []).Jobs.ShouldBe([new PrevisJob(hall, true, true)]);
    }

    [Fact]
    public void AnExteriorBuildsItsClustersTomeFromTheCellsAroundIt()
    {
        var at = Grid(World, -5, 5);
        Grid(Other, -5, 5);

        var jobs = PrevisPlan.Of([at[(1, 0)]], _places, _limits, _ => []).Jobs.ToDictionary(j => j.Cell);

        jobs.Count.ShouldBe(25);
        jobs[at[(1, 0)]].ShouldBe(new PrevisJob(at[(1, 0)], true, true));
        jobs.Values.Count(j => j.Previs).ShouldBe(9);
        jobs.Values.Where(j => j.Previs).Select(j => _places[j.Cell]).ShouldAllBe(p => p!.World == World && Math.Abs(p.X) <= 1 && Math.Abs(p.Y) <= 1);
        jobs.Values.Select(j => _places[j.Cell]).ShouldAllBe(p => p!.World == World && Math.Abs(p.X) <= 2 && Math.Abs(p.Y) <= 2);
    }

    [Fact]
    public void ClustersAreCentredOnMultiplesOfThreeOnBothSidesOfZero()
    {
        var at = Grid(World, -8, 8);

        Centre(PrevisPlan.Of([at[(-2, 0)]], _places, _limits, _ => []), at).ShouldBe((-3, 0));
        Centre(PrevisPlan.Of([at[(2, -4)]], _places, _limits, _ => []), at).ShouldBe((3, -3));
        Centre(PrevisPlan.Of([at[(-1, 1)]], _places, _limits, _ => []), at).ShouldBe((0, 0));
    }

    [Fact]
    public void ACellNamingAFormNoPluginHasDropsOnlyTheCellsReadingIt()
    {
        var at = Grid(World, -8, 8);
        var hall = Cell(null);

        var plan = PrevisPlan.Of([at[(0, 0)], at[(6, 0)], hall], _places, _limits, c => c == at[(-2, 2)] ? [Gone] : c == hall ? [Gone, Lost] : []);

        plan.Skipped.Keys.ShouldBe([at[(0, 0)], hall], ignoreOrder: true);
        plan.Skipped[at[(0, 0)]].ShouldBe([Gone]);
        plan.Skipped[hall].ShouldBe([Gone, Lost]);
        plan.Jobs.Where(j => j.Precombine).Select(j => j.Cell).ShouldBe([at[(6, 0)]]);
    }

    [Fact]
    public void AClusterWithoutItsCentreCellIsDropped()
    {
        var at = Grid(World, -4, 4);
        _places.Remove(at[(0, 0)]);

        var plan = PrevisPlan.Of([at[(1, 1)]], _places, _limits, _ => []);

        plan.Jobs.ShouldBeEmpty();
        plan.Skipped.ShouldHaveSingleItem().Key.ShouldBe(at[(1, 1)]);
        plan.Skipped[at[(1, 1)]].ShouldBeEmpty();
    }

    [Fact]
    public void ACellMarkedNoPrevisGetsMeshesAloneAndItsClusterStillATome()
    {
        var at = Grid(World, -4, 4);
        var hall = Cell(null);
        _limits[hall] = _limits[at[(1, 1)]] = PrevisLimits.NoPrevis;

        var jobs = PrevisPlan.Of([hall, at[(1, 1)]], _places, _limits, _ => []).Jobs.ToDictionary(j => j.Cell);

        jobs[hall].ShouldBe(new PrevisJob(hall, true, false));
        jobs[at[(1, 1)]].ShouldBe(new PrevisJob(at[(1, 1)], true, false));
        jobs.Values.Count(j => j.Previs).ShouldBe(8);
    }

    [Fact]
    public void ALightPluginsCellGetsNoMeshesAndNothingIsBuiltWhereTheTomeWouldBeNamedForOne()
    {
        var at = Grid(World, -4, 7);
        var hall = Cell(null);
        _limits[hall] = _limits[at[(1, 1)]] = _limits[at[(3, 3)]] = PrevisLimits.Light;

        var plan = PrevisPlan.Of([hall, at[(1, 1)], at[(4, 4)]], _places, _limits, _ => []);

        plan.Unusable.ShouldBe([hall, at[(4, 4)]], ignoreOrder: true);
        plan.Skipped.ShouldBeEmpty();
        plan.Jobs.ShouldNotContain(j => j.Precombine);
        plan.Jobs.Count(j => j.Previs).ShouldBe(9);
    }

    private static (int, int) Centre(PrevisPlan plan, Dictionary<(int, int), FormKey> at)
    {
        var cluster = plan.Jobs.Where(j => j.Previs).Select(j => at.Single(a => a.Value == j.Cell).Key).ToList();
        return ((int)cluster.Average(c => c.Item1), (int)cluster.Average(c => c.Item2));
    }

    private Dictionary<(int, int), FormKey> Grid(FormKey world, int from, int to)
    {
        var at = new Dictionary<(int, int), FormKey>();
        for (var y = from; y <= to; y++)
        {
            for (var x = from; x <= to; x++)
            {
                at[(x, y)] = Cell(new PrevisPlace(world, x, y));
            }
        }
        return at;
    }

    private FormKey Cell(PrevisPlace? place)
    {
        var key = new FormKey(Master, _next++);
        _places[key] = place;
        return key;
    }
}
