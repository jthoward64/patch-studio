// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class CellLinkExportTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Base.esm");
    private static readonly ModKey Patch = ModKey.FromFileName("Patch.esp");

    [Fact]
    public void WritesACellsLocationAsAnOverrideOfTheCellAloneInItsBlockOrWorldspace()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        Edit[] edits =
        [
            new Edit(ids.Interior, new SetLink(RecordLink.Location, ids.Home)),
            new Edit(ids.Exterior, new SetLink(RecordLink.Location, ids.Home)),
        ];
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var (reader, opened) = (new PluginReader(data), new List<ModKey>());
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source), open: plugin =>
        {
            opened.Add(plugin);
            return reader.Open(plugin);
        });

        records[ids.Interior].Link(RecordLink.Location).ShouldBe(ids.Town);
        records[ids.Interior].Plugin.ShouldBe(Patch);
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        var result = Exporter.Export(plan, records, modlist, tree.Path("out"), "Homes", groupOf: null);

        plan.Unexpressed.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        opened.ShouldBe(records.Values.Select(r => r.Plugin).Distinct(), ignoreOrder: true);
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Homes.esp"), SkyrimRelease.SkyrimSE);
        patch.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([Base, Patch]);
        var cells = patch.EnumerateMajorRecords<ICellGetter>().ToDictionary(c => c.FormKey);
        cells.Keys.ShouldBe([ids.Interior, ids.Exterior], ignoreOrder: true);
        foreach (var cell in cells.Values)
        {
            cell.Location.FormKey.ShouldBe(ids.Home);
            cell.Temporary.ShouldBeEmpty();
            cell.Persistent.ShouldBeEmpty();
        }
        cells[ids.Interior].EditorID.ShouldBe("HomeInteriorPatched");
        patch.Worldspaces.ShouldHaveSingleItem().FormKey.ShouldBe(ids.World);
        patch.EnumerateMajorRecords<IPlacedObjectGetter>().ShouldBeEmpty();
    }

    [Fact]
    public void WritesARenamedWorldspaceWithoutItsCells()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        Edit[] edits = [new Edit(ids.World, new SetName("Wide World"))];
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source), open: new PluginReader(data).Open);

        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        Exporter.Export(plan, records, modlist, tree.Path("out"), "World", groupOf: null).Problems.ShouldBeEmpty();

        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/World.esp"), SkyrimRelease.SkyrimSE);
        var world = patch.Worldspaces.ShouldHaveSingleItem();
        (world.FormKey, world.Name?.String).ShouldBe((ids.World, "Wide World"));
        patch.EnumerateMajorRecords<ICellGetter>().ShouldBeEmpty();
        patch.EnumerateMajorRecords<IPlacedObjectGetter>().ShouldBeEmpty();
    }

    [Fact]
    public void WritesALocationsParentLocation()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        Edit[] edits = [new Edit(ids.Home, new SetLink(RecordLink.ParentLocation, ids.Town))];
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source), open: new PluginReader(data).Open);

        records[ids.Home].Link(RecordLink.ParentLocation).ShouldBeNull();
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Places", groupOf: null).Problems.ShouldBeEmpty();

        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Places.esp"), SkyrimRelease.SkyrimSE);
        var home = patch.Locations.ShouldHaveSingleItem();
        (home.FormKey, home.ParentLocation.FormKey).ShouldBe((ids.Home, ids.Town));
    }

    [Fact]
    public void WritesACellsFormsWaterHeightAndFlags()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var forms = new Dictionary<RecordLink, FormKey>
        {
            [RecordLink.LightingTemplate] = FormKey.Factory("000A01:Base.esm"),
            [RecordLink.ImageSpace] = FormKey.Factory("000A02:Base.esm"),
            [RecordLink.Music] = FormKey.Factory("000A03:Base.esm"),
            [RecordLink.AcousticSpace] = FormKey.Factory("000A04:Base.esm"),
            [RecordLink.EncounterZone] = FormKey.Factory("000A05:Base.esm"),
            [RecordLink.SkyRegion] = FormKey.Factory("000A06:Base.esm"),
        };
        Edit[] edits =
        [
            .. forms.Select(f => new Edit(ids.Interior, new SetLink(f.Key, f.Value))),
            new Edit(ids.Interior, new SetField(RecordField.WaterHeight, -12.5)),
            new Edit(ids.Interior, new SetRecordFlag(RecordFlagKind.PublicArea, true)),
        ];
        var records = resolver.Resolve([ids.Interior], [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source), open: new PluginReader(data).Open);

        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        plan.Unexpressed.ShouldBeEmpty();
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Cells", groupOf: null).Problems.ShouldBeEmpty();

        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Cells.esp"), SkyrimRelease.SkyrimSE);
        var cell = patch.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem();
        (cell.LightingTemplate.FormKey, cell.ImageSpace.FormKey, cell.Music.FormKey, cell.AcousticSpace.FormKey, cell.EncounterZone.FormKey, cell.SkyAndWeatherFromRegion.FormKey)
            .ShouldBe((forms[RecordLink.LightingTemplate], forms[RecordLink.ImageSpace], forms[RecordLink.Music], forms[RecordLink.AcousticSpace], forms[RecordLink.EncounterZone], forms[RecordLink.SkyRegion]));
        cell.WaterHeight.ShouldBe(-12.5f);
        cell.Flags.ShouldBe(Cell.Flag.IsInteriorCell | Cell.Flag.PublicArea);
        records[ids.Interior].Flag(RecordFlagKind.PublicArea).ShouldBe(false);
        records[ids.Interior].Flag(RecordFlagKind.SunlightShadows).ShouldBeNull();
    }

    [Fact]
    public void EmptiesACellsLocationWhenTheLinkIsSetToNothing()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        Edit[] edits = [new Edit(ids.Interior, new SetLink(RecordLink.Location, null))];
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source), open: new PluginReader(data).Open);

        EffectiveContext.Of(records[ids.Interior], edits, modlist).ChangedLinks.ShouldBe(new Dictionary<RecordLink, FormKey?> { [RecordLink.Location] = null });
        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);
        Exporter.Export(plan, records, modlist, tree.Path("out"), "Homes", groupOf: null).Problems.ShouldBeEmpty();

        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Homes.esp"), SkyrimRelease.SkyrimSE);
        patch.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem().Location.IsNull.ShouldBeTrue();
    }

    [Fact]
    public void LeavesANestedRecordUnwrittenWithoutAWayToOpenItsPlugin()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        Edit[] edits = [new Edit(ids.Interior, new SetLink(RecordLink.Location, ids.Home))];
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source));

        var plan = ExportPlan.Make(edits.Select(AppliedEdit.Manual), [writer], records, chosen: null);

        Exporter.Export(plan, records, modlist, tree.Path("out"), "Homes", groupOf: null).Problems
            .ShouldBe([new FromWriter(writer.Info, new CannotOverride(ids.Interior, "Cell"))]);
    }

    [Fact]
    public void TellsWhetherAFormIsARecordOfAType()
    {
        using var tree = new TempTree();
        var (data, ids) = Modlist(tree);
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));

        resolver.IsRecordType(ids.Home, "Location").ShouldBe(true);
        resolver.IsRecordType(ids.Home, "Static").ShouldBe(false);
        resolver.IsRecordType(ids.Interior, "Cell").ShouldBe(true);
        resolver.IsRecordType(FormKey.Factory("000FFF:Base.esm"), "Location").ShouldBe(false);
        resolver.IsRecordType(ids.Home, "NoSuchType").ShouldBeNull();
    }

    private sealed record Ids(FormKey Interior, FormKey Exterior, FormKey World, FormKey Town, FormKey Home);

    private static (GameData Data, Ids Ids) Modlist(TempTree tree)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(Base, SkyrimRelease.SkyrimSE);
        var town = master.Locations.AddNew("Town");
        var home = master.Locations.AddNew("Home");
        var rock = master.Statics.AddNew("Rock");
        var interior = new Cell(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "HomeInterior", Flags = Cell.Flag.IsInteriorCell };
        interior.Location.SetTo(town);
        interior.Temporary.Add(Placed(master, rock));
        interior.Persistent.Add(Placed(master, rock));
        master.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 0,
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [interior] }],
        });
        var world = master.Worldspaces.AddNew("World");
        var exterior = new Cell(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Field", Grid = new CellGrid { Point = new P2Int(1, 1) } };
        exterior.Temporary.Add(Placed(master, rock));
        world.SubCells.Add(new WorldspaceBlock
        {
            BlockNumberX = 0,
            BlockNumberY = 0,
            GroupType = GroupTypeEnum.ExteriorCellBlock,
            Items = [new WorldspaceSubBlock { BlockNumberX = 0, BlockNumberY = 0, GroupType = GroupTypeEnum.ExteriorCellSubBlock, Items = [exterior] }],
        });
        Write(tree, master, $"{mods}/Base/Base.esm");

        var patch = new SkyrimMod(Patch, SkyrimRelease.SkyrimSE);
        var cache = master.ToImmutableLinkCache();
        cache.ResolveContext<ICell, ICellGetter>(interior.FormKey).GetOrAddAsOverride(patch).EditorID = "HomeInteriorPatched";
        Write(tree, patch, $"{mods}/Patch/Patch.esp");

        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n"));
        return (data, new Ids(interior.FormKey, exterior.FormKey, world.FormKey, town.FormKey, home.FormKey));
    }

    private static PlacedObject Placed(SkyrimMod mod, Static of) => new(mod.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(of.FormKey) };

    private static void Write(TempTree tree, SkyrimMod mod, string path)
    {
        tree.Dir(Path.GetDirectoryName(path)!);
        mod.WriteToBinary(tree.Path(path));
    }
}
