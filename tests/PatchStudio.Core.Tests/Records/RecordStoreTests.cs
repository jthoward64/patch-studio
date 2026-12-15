// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Exceptions;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordStoreTests
{
    [Fact]
    public void LeavesOutARecordMutagenCannotCopyAndKeepsTheRest()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var good = master.Armors.AddNew("Good");
        var broken = master.Armors.AddNew("Broken");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
        // as Mutagen fails on a Fallout 4 object template property it does not read
        var store = new RecordStore(data, r => r.FormKey == broken.FormKey ? throw RecordException.Enrich(new NotImplementedException(), r) : r.DeepCopy());

        var records = store.Get(armor, RecordCatalog.Read(data, armor).Records);

        records.Keys.ShouldBe([good.FormKey]);
    }

    [Fact]
    public void ReadsRecordsOfSeveralTypesInOneGoEachAsItsOwnType()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        var sword = master.Weapons.AddNew("Sword");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var kinds = RecordKinds.For(GameRelease.SkyrimSE);
        var (armor, weapon) = (kinds.Single(k => k.Name == "Armor"), kinds.Single(k => k.Name == "Weapon"));
        var copied = 0;
        var store = new RecordStore(data, r =>
        {
            Interlocked.Increment(ref copied);
            return r.DeepCopy();
        });

        store.Read([(armor, RecordCatalog.Read(data, armor).Records), (weapon, RecordCatalog.Read(data, weapon).Records)]);

        store.Find(cuirass.FormKey).ShouldBeAssignableTo<IArmorGetter>();
        store.Find(sword.FormKey).ShouldBeAssignableTo<IWeaponGetter>();
        store.Get(weapon, RecordCatalog.Read(data, weapon).Records).Keys.ShouldBe([sword.FormKey]);
        copied.ShouldBe(2);
    }

    [Fact]
    public void ReadsKeywordsWithoutCopyingTheRecords()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var mark = master.Keywords.AddNew("Mark");
        var coin = master.MiscItems.AddNew("Coin");
        coin.Keywords = [mark.ToLink()];
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var misc = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "MiscItem");
        var copied = 0;
        var store = new RecordStore(data, r =>
        {
            Interlocked.Increment(ref copied);
            return r.DeepCopy();
        });

        store.Keywords([(misc, RecordCatalog.Read(data, misc).Records)])[coin.FormKey].ShouldBe([mark.FormKey]);

        (copied, store.Find(coin.FormKey)).ShouldBe((0, null));
    }

    [Fact]
    public void KeepsACellWithoutItsPlacedReferences()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var inside = new Cell(master) { EditorID = "Inside", Flags = Cell.Flag.IsInteriorCell };
        inside.Temporary.Add(new PlacedObject(master));
        inside.Persistent.Add(new PlacedObject(master));
        master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inside] }] });
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var kind = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Cell");

        var cell = new RecordStore(data).Get(kind, RecordCatalog.Read(data, kind).Records).Values.ShouldHaveSingleItem().ShouldBeAssignableTo<ICellGetter>()!;

        (cell.EditorID, cell.Persistent.Count, cell.Temporary.Count).ShouldBe(("Inside", 0, 0));
    }

    [Fact]
    public void ReadsARecordItCannotCopyOnce()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        master.Armors.AddNew("Good");
        var broken = master.Armors.AddNew("Broken");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
        var tries = 0;
        var store = new RecordStore(data, r =>
        {
            if (r.FormKey != broken.FormKey)
            {
                return r.DeepCopy();
            }
            Interlocked.Increment(ref tries);
            throw RecordException.Enrich(new NotImplementedException(), r);
        });
        var records = RecordCatalog.Read(data, armor).Records;

        store.Get(armor, records);
        store.Get(armor, records);

        tries.ShouldBe(1);
    }
}
