// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class LayerOperationsTests
{
    // a, then a folder holding b and c, then d; b active
    private static readonly Project Stacked = new(
        "P", null, [.. new[] { "a", "b", "c", "d" }.Select(id => new RulesLayer(id, id.ToUpperInvariant(), EspWriter.Id))],
        [new LayerItem("a"), new FolderItem("F", [new LayerItem("b"), new LayerItem("c", Enabled: false)]), new LayerItem("d")], "b");

    private static string Order(Project project) => string.Join(",", StackOrder.Layers(project.Stack).Select(l => l.Enabled ? l.Layer : $"({l.Layer})"));

    [Fact]
    public void ANewLayerGoesDirectlyAboveTheActiveOneOfItsTargetInItsFolderElseAboveTheHighestOfItsTargetElseOnTop()
    {
        var added = LayerOperations.Add(Stacked, new RulesLayer("e", "E", EspWriter.Id));

        Order(added).ShouldBe("a,b,e,(c),d");
        ((FolderItem)added.Stack[1]).Items.Select(i => ((LayerItem)i).Layer).ShouldBe(["b", "e", "c"]);
        added.ActiveLayer.ShouldBe("e");
        Order(LayerOperations.Add(Stacked with { ActiveLayer = null }, new RulesLayer("e", "E", EspWriter.Id))).ShouldBe("a,b,(c),d,e");
        var kid = LayerOperations.Add(Stacked, new RulesLayer("k", "K", "kid"));
        Order(kid).ShouldBe("a,b,(c),d,k");
        Order(LayerOperations.Add(kid with { ActiveLayer = "a" }, new RulesLayer("l", "L", "kid"))).ShouldBe("a,b,(c),d,k,l");
        var below = kid with { Stack = [new LayerItem("k"), .. Stacked.Stack], ActiveLayer = "a" };
        Order(LayerOperations.Add(below, new RulesLayer("l", "L", "kid"))).ShouldBe("k,l,a,b,(c),d");
    }

    [Fact]
    public void TheProjectInGameOrderHasEveryLayerAPluginHoldsBelowEveryLayerAFrameworkAppliesWhereverTheStackPutsThem()
    {
        var mixed = LayerOperations.Add(Stacked, new RulesLayer("k", "K", "kid")) with { Stack = [new LayerItem("k"), .. Stacked.Stack] };

        mixed.Enabled.Select(l => l.Id).ShouldBe(["a", "b", "d", "k"]);
        Order(LayerOperations.Through(mixed, "b")).ShouldBe("(k),a,b,(c),(d)");
    }

    [Fact]
    public void DeletingTheActiveLayerMakesTheOneBelowItActiveAndTheLowestWhenThereIsNone()
    {
        var deleted = LayerOperations.Delete(Stacked, "b");

        Order(deleted).ShouldBe("a,(c),d");
        deleted.Layers.Select(l => l.Id).ShouldBe(["a", "c", "d"]);
        deleted.ActiveLayer.ShouldBe("a");
        LayerOperations.Delete(Stacked with { ActiveLayer = "a" }, "a").ActiveLayer.ShouldBe("b");
        LayerOperations.Delete(Stacked, "d").ActiveLayer.ShouldBe("b");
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
    public void EnablingRenamingActivatingAndTheStackThroughALayer()
    {
        Order(LayerOperations.SetEnabled(Stacked, "c", true)).ShouldBe("a,b,c,d");
        LayerOperations.Rename(Stacked, "d", "Top").Layers.Single(l => l.Id == "d").Name.ShouldBe("Top");
        LayerOperations.Activate(Stacked, "d").ActiveLayer.ShouldBe("d");
        Order(LayerOperations.Through(Stacked, "b")).ShouldBe("a,b,(c),(d)");
        LayerOperations.NewId(Stacked).ShouldBe("5");
        LayerOperations.NewId(Stacked with { Layers = [new RulesLayer("1", "1", EspWriter.Id)] }).ShouldBe("2");
    }
}
