// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Import;

public sealed class EspImporterTests
{
    [Fact]
    public void TurnsAPluginsOverridesIntoEditsAgainstTheVersionBefore()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var light = master.Keywords.AddNew("ArmorLight");
        var cuirass = master.Armors.AddNew("IronCuirass");
        cuirass.Name = "Iron Cuirass";
        cuirass.Weight = 30;
        cuirass.Keywords = [heavy.ToLink()];
        var list = master.LeveledItems.AddNew("LItemArmor");
        list.Entries = [];
        var chest = master.Containers.AddNew("Chest");
        chest.Items = [new ContainerEntry { Item = new ContainerItem { Item = cuirass.ToLink<IItemGetter>(), Count = 1 } }];
        var purse = master.Containers.AddNew("Purse");
        var forms = master.FormLists.AddNew("ArmorList");
        forms.Items.AddRange([heavy.ToLink<ISkyrimMajorRecordGetter>(), heavy.ToLink<ISkyrimMajorRecordGetter>(), light.ToLink<ISkyrimMajorRecordGetter>()]);
        Write(tree, master, $"{mods}/Base/Base.esm");

        var earlier = new SkyrimMod(ModKey.FromFileName("Earlier.esp"), SkyrimRelease.SkyrimSE);
        earlier.Armors.GetOrAddAsOverride(cuirass).Name = "Rusty Cuirass";
        Write(tree, earlier, $"{mods}/Earlier/Earlier.esp");

        var mine = new SkyrimMod(ModKey.FromFileName("Mine.esp"), SkyrimRelease.SkyrimSE);
        var over = mine.Armors.GetOrAddAsOverride(earlier.Armors.Single());
        over.Keywords = [light.ToLink()];
        over.Weight = 12;
        over.EnchantmentAmount = 5;
        mine.LeveledItems.GetOrAddAsOverride(list).Entries =
            [new LeveledItemEntry { Data = new LeveledItemEntryData { Level = 4, Count = 1, Reference = cuirass.ToLink<IItemGetter>() } }];
        var listed = mine.FormLists.GetOrAddAsOverride(forms).Items;
        listed.RemoveAll(i => i.FormKey == heavy.FormKey);
        listed.Add(cuirass.ToLink<ISkyrimMajorRecordGetter>());
        mine.Containers.GetOrAddAsOverride(chest).Items![0].Item.Count = 5;
        mine.Containers.GetOrAddAsOverride(purse).Items = [new ContainerEntry { Item = new ContainerItem { Item = cuirass.ToLink<IItemGetter>(), Count = 40000 } }];
        mine.Keywords.AddNew("NewKeyword");
        Write(tree, mine, $"{mods}/Mine/Mine.esp");

        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Earlier.esp\n*Mine.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Mine\n+Earlier\n+Base\n"));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));

        var result = EspImporter.Import(resolver, mine.ModKey, Project.Of([]));

        result.Actions.OfType<CreateRecord>().ShouldBe([new CreateRecord("Keyword", new FormKey(ProjectRecords.Plugin, ProjectRecords.First(GameRelease.SkyrimSE, null)), "NewKeyword")]);
        result.Actions.OfType<AddRule>().Select(a => a.Rule).ShouldBe(
        new Edit[]
        {
            new(cuirass.FormKey, new AddKeyword(new KeywordForm(light.FormKey))),
            new(cuirass.FormKey, new RemoveKeyword(new KeywordForm(heavy.FormKey))),
            new(cuirass.FormKey, new SetField(RecordField.Weight, 12)),
            new(forms.FormKey, new RemoveFromFormList(heavy.FormKey)),
            new(forms.FormKey, new AddToFormList(cuirass.FormKey)),
            new(list.FormKey, new DistributeItem(cuirass.FormKey, 4, 1)),
            new(purse.FormKey, new DistributeItem(cuirass.FormKey, Count: 40000)),
        }.Select(Rule.For).Append(new Rule(new FormIs(cuirass.FormKey), [new CarryField("EnchantmentAmount")])), ignoreOrder: true);
        result.Carried.ShouldBe(
        [
            new Carried("Container", new CarriedChange(CarriedKind.ChangedEntries), 1),
        ]);
        result.Stored.ShouldHaveSingleItem().ShouldBeAssignableTo<IArmorGetter>().ShouldNotBeNull().EnchantmentAmount.ShouldBe((ushort)5);
    }

    [Fact]
    public void AFieldTheVersionBeforeHadNoValueForIsStillSet()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var club = master.Weapons.AddNew("Club");
        Write(tree, master, $"{mods}/Base/Base.esm");
        var mine = new SkyrimMod(ModKey.FromFileName("Mine.esp"), SkyrimRelease.SkyrimSE);
        mine.Weapons.GetOrAddAsOverride(club).BasicStats = new WeaponBasicStats { Weight = 4, Value = 10, Damage = 7 };
        Write(tree, mine, $"{mods}/Mine/Mine.esp");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Mine.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Mine\n+Base\n"));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        RecordReaders.For(GameRelease.SkyrimSE).Get(resolver.Resolve([club.FormKey], [])[club.FormKey].Record, RecordField.Weight).ShouldBe(4);

        var result = EspImporter.Import(resolver, mine.ModKey, Project.Of([]));

        result.Actions.Cast<AddRule>().Select(a => a.Rule).ShouldBe(
        new Edit[]
        {
            new(club.FormKey, new SetField(RecordField.Weight, 4)),
            new(club.FormKey, new SetField(RecordField.Value, 10)),
            new(club.FormKey, new SetField(RecordField.Damage, 7)),
        }.Select(Rule.For), ignoreOrder: true);
        result.Carried.ShouldBeEmpty();
    }

    private static void Write(TempTree tree, SkyrimMod mod, string path)
    {
        tree.Dir(Path.GetDirectoryName(path)!);
        mod.WriteToBinary(tree.Path(path));
    }
}
