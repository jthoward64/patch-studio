// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.RobCo;

/// <summary>RobCo Patcher taking items out of containers and NPC inventories, as object_leveledLists.cpp and object_npcs.cpp do.</summary>
public sealed class RobCoInventoryTests
{
    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly TestModlist _modlist;

    public RobCoInventoryTests()
    {
        _modlist = new TestModlist(GameRelease.Fallout4, _master);
        _modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableLeveledListPatching=1\niEnableNPCPatching=1\n";
    }

    [Fact]
    public void AContainerTakesOutTheFirstEntryOfEachPluginAndIdAfterWhatItGetsAndSkipsAnEditorId()
    {
        var ammo = _master.Ammunitions.AddNew("Ammo10mm");
        var other = _master.Ammunitions.AddNew("Ammo9mm");
        var gun = _master.Weapons.AddNew("Gun");
        var crate = _master.Containers.AddNew("Crate");
        crate.Items = [Entry(ammo, 5), Entry(gun, 1), Entry(ammo, 7)];
        _modlist.Files["F4SE/Plugins/RobCo_Patcher/leveledList/a.ini"] =
            $"filterByContainers={Pipe(crate)}:addToContainers={Pipe(other)}~30:removeFromContainers={Pipe(ammo)}~5, Gun";

        Changes(crate).ShouldBe([new DistributeItem(other.FormKey, Count: 30), new RemoveItem(ammo.FormKey, First: true)]);
        Items(crate).ShouldBe([(gun.FormKey, 1), (ammo.FormKey, 7), (other.FormKey, 30)]);
    }

    [Fact]
    public void AContainerTakesACountAboveAShortsAndRefusesANegativeOne()
    {
        var ammo = _master.Ammunitions.AddNew("Ammo10mm");
        var other = _master.Ammunitions.AddNew("Ammo9mm");
        var crate = _master.Containers.AddNew("Crate");
        _modlist.Files["F4SE/Plugins/RobCo_Patcher/leveledList/a.ini"] = $"filterByContainers={Pipe(crate)}:addToContainers={Pipe(ammo)}~40000,{Pipe(other)}~-1,{Pipe(other)}~5x";

        Changes(crate).ShouldBe([new DistributeItem(ammo.FormKey, Count: 40000)]);
        Items(crate).ShouldBe([(ammo.FormKey, 40000)]);
    }

    [Fact]
    public void AnNpcTakesOutTheFirstEntryOfEachObjectToRemove()
    {
        var gun = _master.Weapons.AddNew("Gun");
        var raider = _master.Npcs.AddNew("Raider");
        raider.Items = [Entry(gun, 1), Entry(gun, 2)];
        _modlist.Files["F4SE/Plugins/RobCo_Patcher/npc/a.ini"] = $"filterByNpcs={Pipe(raider)}:objectsToRemove={Pipe(gun)}";

        Changes(raider).ShouldBe([new RemoveItem(gun.FormKey, First: true)]);
        Items(raider).ShouldBe([(gun.FormKey, 2)]);
    }

    private static ContainerEntry Entry(IItemGetter item, int count) =>
        new() { Item = new ContainerItem { Item = new FormLink<IItemGetter>(item.FormKey), Count = count } };

    // the record's items once a plugin written from the rules' Edits overrides it
    private IEnumerable<(FormKey, int)> Items(IMajorRecordGetter record)
    {
        var context = _modlist.Context(record);
        var patched = PatchStudio.Core.Export.EditPreview.Of(context, [.. Expanded(record)], _modlist);
        var items = patched switch
        {
            IContainerGetter container => container.Items,
            INpcGetter npc => npc.Items,
            _ => null,
        };
        return (items ?? []).Select(e => (e.Item.Item.FormKey, e.Item.Count));
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private IEnumerable<Edit> Expanded(IMajorRecordGetter record) =>
        BuiltPatchers.Open("robco", _modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(_modlist.Context(record));

    private IReadOnlyList<Change> Changes(IMajorRecordGetter record) => [.. Expanded(record).Select(e => e.Change)];
}
