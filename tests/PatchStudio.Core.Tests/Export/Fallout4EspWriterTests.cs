// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class Fallout4EspWriterTests
{
    [Fact]
    public void WritesFieldsKeywordsAndDistribution()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var armor = master.Armors.AddNew("Vest");
        armor.Name = "Vest";
        armor.Weight = 5;
        armor.Value = 10;
        var weapon = master.Weapons.AddNew("Pipe");
        var list = master.LeveledItems.AddNew("LL_Armor");
        var npc = master.Npcs.AddNew("Raider");
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kinds.Single(k => k.Name == "Keyword")));
        Edit[] edits =
        [
            new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("PS_Tag"))),
            new Edit(armor.FormKey, new SetField(RecordField.Value, 99)),
            new Edit(armor.FormKey, new SetField(RecordField.ArmorRating, 7)),
            new Edit(weapon.FormKey, new SetField(RecordField.Damage, 30)),
            new Edit(weapon.FormKey, new SetName("Pipe Gun")),
            new Edit(list.FormKey, new DistributeItem(armor.FormKey, Level: 3)),
            new Edit(npc.FormKey, new DistributeItem(weapon.FormKey)),
        ];
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.Fallout4, data.LoadOrder, GameLanguage.Of(data.Source));

        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        var result = Exporter.Export(plan, records, modlist, tree.Path("out"), "Studio", groupOf: null);

        result.Problems.ShouldBeEmpty();
        plan.Unexpressed.ShouldBeEmpty();
        using var patch = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Studio.esp"), Fallout4Release.Fallout4);
        var written = patch.Armors.ShouldHaveSingleItem();
        written.Value.ShouldBe(99);
        written.ArmorRating.ShouldBe((ushort)7);
        written.Keywords!.ShouldHaveSingleItem().FormKey.ShouldBe(patch.Keywords.ShouldHaveSingleItem().FormKey);
        var gun = patch.Weapons.ShouldHaveSingleItem();
        gun.BaseDamage.ShouldBe((ushort)30);
        gun.Name!.String.ShouldBe("Pipe Gun");
        patch.LeveledItems.ShouldHaveSingleItem().Entries!.ShouldHaveSingleItem().Data!.Level.ShouldBe((short)3);
        patch.Npcs.ShouldHaveSingleItem().Items!.ShouldHaveSingleItem().Item.Item.FormKey.ShouldBe(weapon.FormKey);
    }

    [Fact]
    public void ReadsAndWritesALocationsParentLocation()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var commonwealth = master.Locations.AddNew("Commonwealth");
        var sanctuary = master.Locations.AddNew("Sanctuary");
        var vault = master.Locations.AddNew("Vault111");
        sanctuary.ParentLocation.SetTo(commonwealth);
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kinds.Single(k => k.Name == "Keyword")));
        Edit[] edits = [new Edit(vault.FormKey, new SetLink(RecordLink.ParentLocation, sanctuary.FormKey)), new Edit(sanctuary.FormKey, new SetLink(RecordLink.ParentLocation, null))];
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.Fallout4, data.LoadOrder, GameLanguage.Of(data.Source));

        records[sanctuary.FormKey].Link(RecordLink.ParentLocation).ShouldBe(commonwealth.FormKey);
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Studio", groupOf: null).Problems.ShouldBeEmpty();

        using var patch = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Studio.esp"), Fallout4Release.Fallout4);
        var written = patch.Locations.ToDictionary(l => l.FormKey);
        written[vault.FormKey].ParentLocation.FormKey.ShouldBe(sanctuary.FormKey);
        written[sanctuary.FormKey].ParentLocation.IsNull.ShouldBeTrue();
    }

    [Fact]
    public void WritesAnInteriorCellsFormsWaterHeightAndFlags()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var template = master.LightingTemplates.AddNew("Template");
        var zone = master.EncounterZones.AddNew("Zone");
        var music = master.MusicTypes.AddNew("Music");
        var vault = new Cell(master) { EditorID = "Vault", Flags = Cell.Flag.IsInteriorCell | Cell.Flag.HasWater };
        vault.Music.SetTo(music);
        master.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 0,
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [vault] }],
        });
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kinds.Single(k => k.Name == "Keyword")));
        Edit[] edits =
        [
            new Edit(vault.FormKey, new SetLink(RecordLink.LightingTemplate, template.FormKey)),
            new Edit(vault.FormKey, new SetLink(RecordLink.EncounterZone, zone.FormKey)),
            new Edit(vault.FormKey, new SetLink(RecordLink.Music, null)),
            new Edit(vault.FormKey, new SetField(RecordField.WaterHeight, 3)),
            new Edit(vault.FormKey, new SetRecordFlag(RecordFlagKind.HasWater, false)),
            new Edit(vault.FormKey, new SetRecordFlag(RecordFlagKind.SunlightShadows, true)),
        ];
        var records = resolver.Resolve([vault.FormKey], [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.Fallout4, data.LoadOrder, GameLanguage.Of(data.Source), open: new Core.Modlists.Reading.PluginReader(data).Open);

        records[vault.FormKey].Link(RecordLink.Music).ShouldBe(music.FormKey);
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Cells", groupOf: null).Problems.ShouldBeEmpty();

        using var patch = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Cells.esp"), Fallout4Release.Fallout4);
        var cell = patch.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem();
        (cell.LightingTemplate.FormKey, cell.EncounterZone.FormKey, cell.Music.IsNull, cell.WaterHeight).ShouldBe((template.FormKey, zone.FormKey, true, 3f));
        cell.Flags.ShouldBe(Cell.Flag.IsInteriorCell | Cell.Flag.SunlightShadows);
    }

    [Fact]
    public void SetsGlobalsOfEachKindAndReadsThemBack()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var framework = new GlobalShort(master) { EditorID = "ECO_AmmoFramework_455Caliber", Data = 0 };
        var rate = new GlobalFloat(master) { EditorID = "Rate", Data = 1.5f };
        var count = new GlobalInt(master) { EditorID = "Count", Data = 2 };
        foreach (var global in new Global[] { framework, rate, count })
        {
            master.Globals.Add(global);
        }
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kinds.Single(k => k.Name == "Keyword")));
        Edit[] edits =
        [
            new Edit(framework.FormKey, new SetField(RecordField.GlobalValue, 1)),
            new Edit(rate.FormKey, new SetField(RecordField.GlobalValue, 0.25)),
            new Edit(count.FormKey, new SetField(RecordField.GlobalValue, 7)),
        ];
        var records = resolver.Resolve([framework.FormKey, rate.FormKey, count.FormKey], [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.Fallout4, data.LoadOrder, GameLanguage.Of(data.Source), open: new Core.Modlists.Reading.PluginReader(data).Open);

        records.Values.Select(r => r.Field(RecordField.GlobalValue)).ShouldBe([0, 1.5, 2], ignoreOrder: true);
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Globals", groupOf: null).Problems.ShouldBeEmpty();

        using var patch = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Globals.esp"), Fallout4Release.Fallout4);
        var written = patch.Globals.ToDictionary(g => g.FormKey);
        ((IGlobalShortGetter)written[framework.FormKey]).Data.ShouldBe((short)1);
        ((IGlobalFloatGetter)written[rate.FormKey]).Data.ShouldBe(0.25f);
        ((IGlobalIntGetter)written[count.FormKey]).Data.ShouldBe(7);
    }
}
