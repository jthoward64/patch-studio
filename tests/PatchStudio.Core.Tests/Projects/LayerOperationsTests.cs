// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class LayerOperationsTests
{
    // a, then a folder holding b and c, then d
    private static readonly Project Stacked = new(
        "P", null, [.. new[] { "a", "b", "c", "d" }.Select(id => new RulesLayer(id, id.ToUpperInvariant(), EspWriter.Id))],
        [new LayerItem("a"), new FolderItem("f", "F", [new LayerItem("b"), new LayerItem("c", Enabled: false)]), new LayerItem("d")]);

    private static string Order(Project project) => string.Join(",", StackOrder.Layers(project.Stack).Select(l => l.Enabled ? l.Layer : $"({l.Layer})"));

    [Fact]
    public void ANewLayerGoesDirectlyAboveTheActiveOneOfItsTargetInItsFolderElseAboveTheHighestOfItsTargetElseOnTop()
    {
        var added = LayerOperations.Add(Stacked, new RulesLayer("e", "E", EspWriter.Id), "b");

        Order(added).ShouldBe("a,b,e,(c),d");
        ((FolderItem)added.Stack[1]).Items.Select(i => ((LayerItem)i).Layer).ShouldBe(["b", "e", "c"]);
        Order(LayerOperations.Add(Stacked, new RulesLayer("e", "E", EspWriter.Id), null)).ShouldBe("a,b,(c),d,e");
        var kid = LayerOperations.Add(Stacked, new RulesLayer("k", "K", "kid"), "b");
        Order(kid).ShouldBe("a,b,(c),d,k");
        Order(LayerOperations.Add(kid, new RulesLayer("l", "L", "kid"), "a")).ShouldBe("a,b,(c),d,k,l");
        var below = kid with { Stack = [new LayerItem("k"), .. Stacked.Stack] };
        Order(LayerOperations.Add(below, new RulesLayer("l", "L", "kid"), "a")).ShouldBe("k,l,a,b,(c),d");
    }

    [Fact]
    public void TheProjectInGameOrderHasEveryLayerAPluginHoldsBelowEveryLayerAFrameworkAppliesWhereverTheStackPutsThem()
    {
        var mixed = LayerOperations.Add(Stacked, new RulesLayer("k", "K", "kid"), "b") with { Stack = [new LayerItem("k"), .. Stacked.Stack] };

        mixed.Enabled(TestOrder.Plain).Select(l => l.Id).ShouldBe(["a", "b", "d", "k"]);
        Order(LayerOperations.Through(mixed, "b", TestOrder.Plain)).ShouldBe("(k),a,b,(c),(d)");
    }

    [Fact]
    public void AnActiveLayerDeletedGivesWayToTheOneBelowItAndToTheLowestWhenThereIsNone()
    {
        var deleted = LayerOperations.Delete(Stacked, "b");

        Order(deleted).ShouldBe("a,(c),d");
        deleted.Layers.Select(l => l.Id).ShouldBe(["a", "c", "d"]);
        LayerOperations.StillActive("b", Stacked, deleted).ShouldBe("a");
        LayerOperations.StillActive("a", Stacked, LayerOperations.Delete(Stacked, "a")).ShouldBe("b");
        LayerOperations.StillActive("b", Stacked, LayerOperations.Delete(Stacked, "d")).ShouldBe("b");
        LayerOperations.StillActive("b", Stacked, Stacked with { Layers = [], Stack = [] }).ShouldBeNull();
    }

    [Fact]
    public void AProjectOpensWithItsTopmostLayerMadeByHandActiveElseItsTopmost()
    {
        static RulesLayer Built(RulesLayer layer) => layer with { Outfits = OutfitChoices.None };

        LayerOperations.FirstActive(Stacked).ShouldBe("d");
        LayerOperations.FirstActive(Stacked with { Layers = [.. Stacked.Layers.Select(l => l.Id == "d" ? Built(l) : l)] }).ShouldBe("c");
        LayerOperations.FirstActive(Stacked with { Layers = [.. Stacked.Layers.Select(Built)] }).ShouldBe("d");
    }

    [Fact]
    public void MovingKeepsWhetherALayerIsEnabledAndGoesIntoTheFolderOfTheLayerBelowIt()
    {
        Order(LayerOperations.MoveAbove(Stacked, "c", "d")).ShouldBe("a,b,d,(c)");
        Order(LayerOperations.MoveAbove(Stacked, "d", "a")).ShouldBe("a,d,b,(c)");
        Order(LayerOperations.MoveAbove(Stacked, "a", "b")).ShouldBe("b,a,(c),d");
        ((FolderItem)LayerOperations.MoveAbove(Stacked, "a", "b").Stack[0]).Items.Count.ShouldBe(3);
        Order(LayerOperations.MoveToBottom(Stacked, "d")).ShouldBe("d,a,b,(c)");
        LayerOperations.MoveAbove(Stacked, "b", "b").ShouldBeSameAs(Stacked);
    }

    [Fact]
    public void EnablingRenamingAndTheStackThroughALayer()
    {
        Order(LayerOperations.SetEnabled(Stacked, "c", true)).ShouldBe("a,b,c,d");
        LayerOperations.Rename(Stacked, "d", "Top").Layers.Single(l => l.Id == "d").Name.ShouldBe("Top");
        Order(LayerOperations.Through(Stacked, "b", TestOrder.Plain)).ShouldBe("a,b,(c),(d)");
        LayerOperations.NewId(Stacked).ShouldBe("5");
        LayerOperations.NewId(Stacked with { Layers = [new RulesLayer("1", "1", EspWriter.Id)] }).ShouldBe("2");
    }

    [Fact]
    public void MovingWithinASectionPassesOnlyItsOwnLayersAndStopsAtEitherEnd()
    {
        // a, k (kid), b, l (kid), c: the plugin's a, b, c and KID's k, l
        var mixed = new Project(
            "P", null,
            [new RulesLayer("a", "A", EspWriter.Id), new RulesLayer("k", "K", "kid"), new RulesLayer("b", "B", EspWriter.Id), new RulesLayer("l", "L", "kid"), new RulesLayer("c", "C", EspWriter.Id)],
            [new LayerItem("a"), new LayerItem("k"), new LayerItem("b"), new LayerItem("l"), new LayerItem("c")]);

        Order(LayerOperations.MoveWithin(mixed, "a", 1)).ShouldBe("k,b,a,l,c");
        Order(LayerOperations.MoveWithin(mixed, "k", 1)).ShouldBe("a,b,l,k,c");
        Order(LayerOperations.MoveWithin(mixed, "c", -1)).ShouldBe("a,k,c,b,l");
        Order(LayerOperations.MoveWithin(mixed, "c", 1)).ShouldBe("a,k,b,l,c");
        Order(LayerOperations.MoveWithin(mixed, "k", -1)).ShouldBe("a,k,b,l,c");
        Order(LayerOperations.MoveBelow(mixed, "c", "a")).ShouldBe("c,a,k,b,l");
    }

    [Fact]
    public void AFolderWrapsALayerWhereItStandsTakesLayersOnTopAndOnRemovalLeavesThemInPlace()
    {
        var folded = LayerOperations.NewFolder(Stacked, "d", "Mine");
        var id = folded.Stack.OfType<FolderItem>().Single(f => f.Name == "Mine").Id;

        id.ShouldNotBeOneOf("a", "b", "c", "d", "f");
        Order(folded).ShouldBe("a,b,(c),d");
        var filled = LayerOperations.MoveInto(folded, "a", id);
        filled.Stack.OfType<FolderItem>().Single(f => f.Id == id).Items.Select(i => ((LayerItem)i).Layer).ShouldBe(["d", "a"]);
        LayerOperations.RenameFolder(filled, id, "Ours").Stack.OfType<FolderItem>().Single(f => f.Id == id).Name.ShouldBe("Ours");
        var removed = LayerOperations.RemoveFolder(filled, id);
        removed.Stack.OfType<FolderItem>().ShouldHaveSingleItem().Id.ShouldBe("f");
        Order(removed).ShouldBe("b,(c),d,a");
        LayerOperations.NewId(folded with { Layers = [.. folded.Layers, new RulesLayer("5", "5", EspWriter.Id)] }).ShouldNotBe(id);
    }
}
