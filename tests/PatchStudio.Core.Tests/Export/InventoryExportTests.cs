// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using Shouldly;
using Fo4 = Mutagen.Bethesda.Fallout4;
using Sk = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Export;

public sealed class InventoryExportTests
{
    [Fact]
    public void TakesOutOfASkyrimContainerByCountAndAddsOnceOnlyWhatItsCountsOfTheItemDoNotCancel()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("Sword");
        var apple = master.Ingestibles.AddNew("Apple");
        var potion = master.Ingestibles.AddNew("Potion");
        var chest = master.Containers.AddNew("Chest");
        chest.Items = [SkEntry(sword.FormKey, 1), SkEntry(sword.FormKey, 3), SkEntry(apple.FormKey, 2), SkEntry(potion.FormKey, 2), SkEntry(potion.FormKey, -2)];
        var barrel = master.Containers.AddNew("Barrel");
        barrel.Items = [SkEntry(sword.FormKey, 1)];
        Edit[] edits =
        [
            new Edit(chest.FormKey, new RemoveItem(sword.FormKey, MinCount: 3, MaxCount: 3)),
            new Edit(chest.FormKey, new RemoveItem(apple.FormKey, MinLevel: 1)),
            new Edit(chest.FormKey, new DistributeItem(sword.FormKey, Count: 5, Once: true)),
            new Edit(chest.FormKey, new DistributeItem(potion.FormKey, Count: 4, Once: true)),
            new Edit(barrel.FormKey, new ClearItems()),
            new Edit(barrel.FormKey, new DistributeItem(apple.FormKey, Count: 2, Once: true)),
        ];

        using var patch = LeveledListExportTests.Export(tree, master, GameRelease.SkyrimSE, edits);

        var containers = ((Sk.ISkyrimModGetter)patch).Containers.ToDictionary(c => c.FormKey);
        Items(containers[chest.FormKey]).ShouldBe(
            [(sword.FormKey, 1), (apple.FormKey, 2), (potion.FormKey, 2), (potion.FormKey, -2), (potion.FormKey, 4)]);
        Items(containers[barrel.FormKey]).ShouldBe([(apple.FormKey, 2)]);
    }

    [Fact]
    public void ACountPastAShortsIsWrittenToAContainerAndLeftOutOfALeveledListWhichCannotHoldIt()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var gold = master.MiscItems.AddNew("Gold");
        var chest = master.Containers.AddNew("Chest");
        var list = master.LeveledItems.AddNew("List");
        Edit[] edits =
        [
            new Edit(chest.FormKey, new DistributeItem(gold.FormKey, Count: 40000)),
            new Edit(list.FormKey, new DistributeItem(gold.FormKey, Count: 2)),
            new Edit(list.FormKey, new DistributeItem(gold.FormKey, Count: 40000)),
        ];

        using var patch = LeveledListExportTests.Export(tree, master, GameRelease.SkyrimSE, edits, edits[2]);

        var written = (Sk.ISkyrimModGetter)patch;
        Items(written.Containers.ShouldHaveSingleItem()).ShouldBe([(gold.FormKey, 40000)]);
        written.LeveledItems.ShouldHaveSingleItem().Entries!.Select(e => (int)e.Data!.Count).ShouldBe([2]);
    }

    [Fact]
    public void TakesEveryEntryOfAFormOutOfASkyrimOutfitAndNpcAndClearsThem()
    {
        using var tree = new TempTree();
        var master = new Sk.SkyrimMod(ModKey.FromFileName("Base.esm"), Sk.SkyrimRelease.SkyrimSE);
        var boots = master.Armors.AddNew("Boots");
        var helm = master.Armors.AddNew("Helm");
        var worn = master.Outfits.AddNew("Worn");
        worn.Items = [Link(boots.FormKey), Link(helm.FormKey), Link(boots.FormKey)];
        var bare = master.Outfits.AddNew("Bare");
        bare.Items = [Link(helm.FormKey)];
        var guard = master.Npcs.AddNew("Guard");
        guard.Items = [SkEntry(boots.FormKey, 1), SkEntry(helm.FormKey, 1), SkEntry(boots.FormKey, 2)];
        Edit[] edits =
        [
            new Edit(worn.FormKey, new RemoveItem(boots.FormKey)),
            new Edit(worn.FormKey, new RemoveItem(helm.FormKey, MinCount: 1)),
            new Edit(bare.FormKey, new ClearItems()),
            new Edit(guard.FormKey, new RemoveItem(boots.FormKey)),
        ];

        using var patch = LeveledListExportTests.Export(tree, master, GameRelease.SkyrimSE, edits);

        var outfits = ((Sk.ISkyrimModGetter)patch).Outfits.ToDictionary(o => o.FormKey);
        outfits[worn.FormKey].Items!.Select(i => i.FormKey).ShouldBe([helm.FormKey]);
        (outfits[bare.FormKey].Items ?? []).ShouldBeEmpty();
        var npc = ((Sk.ISkyrimModGetter)patch).Npcs.ShouldHaveSingleItem();
        npc.Items!.Select(e => (e.Item.Item.FormKey, e.Item.Count)).ShouldBe([(helm.FormKey, 1)]);
    }

    [Fact]
    public void TakesOnlyTheFirstEntryOutOfAFallout4ContainerAndNpc()
    {
        using var tree = new TempTree();
        var master = new Fo4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fo4.Fallout4Release.Fallout4);
        var gun = master.Weapons.AddNew("Gun");
        var ammo = master.Ammunitions.AddNew("Ammo");
        var crate = master.Containers.AddNew("Crate");
        crate.Items = [FoEntry(ammo.FormKey, 10), FoEntry(gun.FormKey, 1), FoEntry(ammo.FormKey, 20)];
        var raider = master.Npcs.AddNew("Raider");
        raider.Items = [FoEntry(gun.FormKey, 1), FoEntry(gun.FormKey, 5)];
        Edit[] edits =
        [
            new Edit(crate.FormKey, new RemoveItem(ammo.FormKey, First: true)),
            new Edit(raider.FormKey, new RemoveItem(gun.FormKey, First: true)),
            new Edit(raider.FormKey, new RemoveItem(ammo.FormKey, First: true)),
        ];

        using var patch = LeveledListExportTests.Export(tree, master, GameRelease.Fallout4, edits);

        var mod = (Fo4.IFallout4ModGetter)patch;
        mod.Containers.ShouldHaveSingleItem().Items!.Select(e => (e.Item.Item.FormKey, e.Item.Count)).ShouldBe([(gun.FormKey, 1), (ammo.FormKey, 20)]);
        mod.Npcs.ShouldHaveSingleItem().Items!.Select(e => (e.Item.Item.FormKey, e.Item.Count)).ShouldBe([(gun.FormKey, 5)]);
    }

    private static IEnumerable<(FormKey, int)> Items(Sk.IContainerGetter container) => (container.Items ?? []).Select(e => (e.Item.Item.FormKey, e.Item.Count));

    private static Sk.ContainerEntry SkEntry(FormKey item, int count) =>
        new() { Item = new Sk.ContainerItem { Item = new FormLink<Sk.IItemGetter>(item), Count = count } };

    private static Fo4.ContainerEntry FoEntry(FormKey item, int count) =>
        new() { Item = new Fo4.ContainerItem { Item = new FormLink<Fo4.IItemGetter>(item), Count = count } };

    private static FormLink<Sk.IOutfitTargetGetter> Link(FormKey item) => new(item);
}
