// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

/// <summary>SkyPatcher taking items out of and adding them once to containers, NPC inventories and outfits, as container.cpp, npc.cpp and outfit.cpp do.</summary>
public sealed class SkyPatcherInventoryTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly TestModlist _modlist;

    public SkyPatcherInventoryTests()
    {
        _modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        _modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableContainerPatching=1\niEnableNPCPatching=1\niEnableOutfitPatching=1\n";
    }

    [Fact]
    public void AContainerClearsTakesOutEveryEntryAndThoseOfACountThenAddsAndAddsOnce()
    {
        var sword = _master.Weapons.AddNew("Sword");
        var apple = _master.Ingestibles.AddNew("Apple");
        var gold = _master.MiscItems.AddNew("Gold");
        var chest = _master.Containers.AddNew("Chest");
        chest.Items = [Entry(sword, 1), Entry(apple, 3), Entry(sword, 2), Entry(apple, 4)];
        var barrel = _master.Containers.AddNew("Barrel");
        barrel.Items = [Entry(gold, 1)];
        _modlist.Files["SKSE/Plugins/SkyPatcher/container/a.ini"] = string.Join('\n',
            $"filterByContainers={Pipe(chest)}:removeFromContainers={Pipe(sword)}:removeContainerObjectsByCount={Pipe(apple)}~3x,{Pipe(gold)}"
                + $":addOnceToContainers={Pipe(apple)}~9,{Pipe(gold)}~2abc,{Pipe(sword)}~0,{Pipe(sword)}~",
            $"filterByContainers={Pipe(barrel)}:clear=true:addToContainers={Pipe(gold)}~40000:addOnceToContainers={Pipe(gold)}");

        Changes(chest).ShouldBe(
        [
            new RemoveItem(sword.FormKey), new RemoveItem(apple.FormKey, MinCount: 3, MaxCount: 3),
            new DistributeItem(apple.FormKey, Count: 9, Once: true), new DistributeItem(gold.FormKey, Count: 2, Once: true),
        ]);
        Items(chest).ShouldBe([(apple.FormKey, 4), (gold.FormKey, 2)]);
        Changes(barrel).ShouldBe([new ClearItems(), new DistributeItem(gold.FormKey, Once: true)]);
        BuiltPatchers.Open("skypatcher", _modlist).RuntimeLayers.ShouldHaveSingleItem().Rules.SelectMany(r => r.Changes)
            .ShouldContain(new FrameworkAction("skypatcher", "addToContainers", $"{Pipe(gold)}~40000"));
    }

    [Fact]
    public void AnNpcClearsTakesOutByEitherCaseOfItsKeyAndByAWrappedCountAndAddsOnceAnEmptyCountAsOne()
    {
        var sword = _master.Weapons.AddNew("Sword");
        var apple = _master.Ingestibles.AddNew("Apple");
        var guard = _master.Npcs.AddNew("Guard");
        guard.Items = [Entry(sword, 1), Entry(apple, -1), Entry(apple, 2)];
        var maid = _master.Npcs.AddNew("Maid");
        maid.Items = [Entry(sword, 1)];
        _modlist.Files["SKSE/Plugins/SkyPatcher/npc/a.ini"] = string.Join('\n',
            $"filterByNpcs={Pipe(guard)}:ObjectsToRemove={Pipe(sword)}:removeInventoryObjectsByCount={Pipe(apple)}~-1:addOnceToInventory={Pipe(sword)}~",
            $"filterByNpcs={Pipe(maid)}:clearInventory=yes:addOnceToInventory={Pipe(apple)}~3");

        Changes(guard).ShouldBe(
        [
            new RemoveItem(sword.FormKey), new RemoveItem(apple.FormKey, MinCount: -1, MaxCount: -1), new DistributeItem(sword.FormKey, Once: true),
        ]);
        Items(guard).ShouldBe([(apple.FormKey, 2), (sword.FormKey, 1)]);
        Changes(maid).ShouldBe([new ClearItems(), new DistributeItem(apple.FormKey, Count: 3, Once: true)]);
        Items(maid).ShouldBe([(apple.FormKey, 3)]);
    }

    [Fact]
    public void AnOutfitClearsTakesOutEveryEntryOfAFormAndAddsOnlyArmorAndLeveledItems()
    {
        var boots = _master.Armors.AddNew("Boots");
        var helm = _master.Armors.AddNew("Helm");
        var sword = _master.Weapons.AddNew("Sword");
        var worn = _master.Outfits.AddNew("Worn");
        worn.Items = [Link(boots), Link(helm), Link(boots)];
        var bare = _master.Outfits.AddNew("Bare");
        bare.Items = [Link(helm)];
        _modlist.Files["SKSE/Plugins/SkyPatcher/outfit/a.ini"] = string.Join('\n',
            $"filterByOutfits={Pipe(worn)}:formsToRemove={Pipe(boots)}:formsToAdd={Pipe(sword)},{Pipe(boots)}",
            $"filterByOutfits={Pipe(bare)}:clear=true");

        Changes(worn).ShouldBe([new RemoveItem(boots.FormKey), new DistributeItem(boots.FormKey)]);
        Forms(worn).ShouldBe([helm.FormKey, boots.FormKey]);
        Changes(bare).ShouldBe([new ClearItems()]);
        Forms(bare).ShouldBeEmpty();
    }

    private static ContainerEntry Entry(IItemGetter item, int count) =>
        new() { Item = new ContainerItem { Item = new FormLink<IItemGetter>(item.FormKey), Count = count } };

    private static FormLink<IOutfitTargetGetter> Link(Armor item) => new(item.FormKey);

    // the record once a plugin written from the rules' Edits overrides it
    private IMajorRecordGetter Patched(IMajorRecordGetter record) =>
        PatchStudio.Core.Export.EditPreview.Of(_modlist.Context(record), [.. Expanded(record)], _modlist);

    private IEnumerable<(FormKey, int)> Items(IMajorRecordGetter record)
    {
        var items = Patched(record) switch
        {
            IContainerGetter container => container.Items,
            INpcGetter npc => npc.Items,
            _ => null,
        };
        return (items ?? []).Select(e => (e.Item.Item.FormKey, e.Item.Count));
    }

    private IEnumerable<FormKey> Forms(IOutfitGetter outfit) => (((IOutfitGetter)Patched(outfit)).Items ?? []).Select(i => i.FormKey);

    private static string Pipe(IMajorRecordGetter record) => $"Skyrim.esm|{record.FormKey.ID:X}";

    private IEnumerable<Edit> Expanded(IMajorRecordGetter record) =>
        BuiltPatchers.Open("skypatcher", _modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(_modlist.Context(record));

    private IReadOnlyList<Change> Changes(IMajorRecordGetter record) => [.. Expanded(record).Select(e => e.Change)];
}
