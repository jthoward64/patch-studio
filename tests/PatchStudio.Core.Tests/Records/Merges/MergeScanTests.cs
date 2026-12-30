// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Core.Records.Merges;
using Shouldly;

namespace PatchStudio.Core.Tests.Records.Merges;

public sealed class MergeScanTests
{
    private readonly SkyrimMod _base = new(ModKey.FromFileName("Base.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AListTwoPluginsOverrideGetsBackWhatTheLowerAddedAndTheWinnerDropped()
    {
        using var tree = new TempTree();
        var (a, b, c, d) = (Misc("A"), Misc("B"), Misc("C"), Misc("D"));
        var list = List("Loot", a, b);
        var lower = Override("Lower.esp", list, a, b, c);
        var winner = Override("Winner.esp", list, a, b, d);

        var merged = MergeScan.Of(SetArmors.Data(tree, _base, lower, winner)).ShouldHaveSingleItem();

        merged.Record.ShouldBe(list.FormKey);
        merged.Kind.RecordType.ShouldBe("LeveledItem");
        merged.Winner.ShouldBe(winner.ModKey);
        merged.Added.ShouldBe([new MergedEntry(c.FormKey, lower.ModKey)]);
        merged.Removed.ShouldBeEmpty();
        merged.Entries.Select(e => ((LeveledItemEntry)e).Data!.Reference.FormKey).ShouldBe([a.FormKey, b.FormKey, c.FormKey, d.FormKey]);
    }

    [Fact]
    public void ADelevPluginsRemovalHoldsUnderAnUntaggedWinner()
    {
        using var tree = new TempTree();
        var (a, b, c) = (Misc("A"), Misc("B"), Misc("C"));
        var list = List("Loot", a, b);
        var delev = Override("Delev.esp", list, a);
        delev.ModHeader.Description = "{{BASH:Delev}}";
        var winner = Override("Winner.esp", list, a, b, c);

        var merged = MergeScan.Of(SetArmors.Data(tree, _base, delev, winner)).ShouldHaveSingleItem();

        merged.Removed.ShouldBe([new MergedEntry(b.FormKey, delev.ModKey)]);
        merged.Added.ShouldBeEmpty();
    }

    [Fact]
    public void AListOneOtherPluginOverridesIsLeftAlone()
    {
        using var tree = new TempTree();
        var (a, b) = (Misc("A"), Misc("B"));
        var list = List("Loot", a, b);
        var only = Override("Only.esp", list, a);

        MergeScan.Of(SetArmors.Data(tree, _base, only)).ShouldBeEmpty();
    }

    [Fact]
    public void AContainerGetsBackAnItemALowerPluginAdded()
    {
        using var tree = new TempTree();
        var (a, b, c) = (Misc("A"), Misc("B"), Misc("C"));
        var chest = _base.Containers.AddNew("Chest");
        chest.Items = [Item(a)];
        var lower = new SkyrimMod(ModKey.FromFileName("Lower.esp"), SkyrimRelease.SkyrimSE);
        lower.Containers.GetOrAddAsOverride(chest).Items = [Item(a), Item(b)];
        var winner = new SkyrimMod(ModKey.FromFileName("Winner.esp"), SkyrimRelease.SkyrimSE);
        winner.Containers.GetOrAddAsOverride(chest).Items = [Item(a), Item(c)];

        var merged = MergeScan.Of(SetArmors.Data(tree, _base, lower, winner)).ShouldHaveSingleItem();

        merged.Kind.RecordType.ShouldBe("Container");
        merged.Added.ShouldBe([new MergedEntry(b.FormKey, lower.ModKey)]);
        merged.Entries.Select(e => ((ContainerEntry)e).Item.Item.FormKey).ShouldBe([a.FormKey, c.FormKey, b.FormKey]);
    }

    private MiscItem Misc(string editorId) => _base.MiscItems.AddNew(editorId);

    private LeveledItem List(string editorId, params MiscItem[] items)
    {
        var list = _base.LeveledItems.AddNew(editorId);
        list.Entries = [.. items.Select(Entry)];
        return list;
    }

    private static SkyrimMod Override(string plugin, LeveledItem list, params MiscItem[] items)
    {
        var mod = new SkyrimMod(ModKey.FromFileName(plugin), SkyrimRelease.SkyrimSE);
        mod.LeveledItems.GetOrAddAsOverride(list).Entries = [.. items.Select(Entry)];
        return mod;
    }

    private static LeveledItemEntry Entry(MiscItem item) =>
        new() { Data = new LeveledItemEntryData { Level = 1, Count = 1, Reference = item.ToLink<IItemGetter>() } };

    private static ContainerEntry Item(MiscItem item) => new() { Item = new ContainerItem { Item = item.ToLink<IItemGetter>(), Count = 1 } };
}
