// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Previsibine;
using PatchStudio.RecordFiles.Fallout4;
using PatchStudio.RecordFiles.Skyrim;
using Shouldly;

namespace PatchStudio.Core.Tests.Previsibine;

/// <summary>What previsibine says of cells as Edits, and the numbering its form ids follow.</summary>
public sealed class PrevisEditsTests
{
    private static readonly DateOnly Day = new(2026, 12, 21);
    private static readonly ModKey Master = ModKey.FromFileName("Master.esm");
    private static readonly ModKey Mod = ModKey.FromFileName("Mod.esp");
    private static readonly ModKey Game = ModKey.FromFileName("Fallout4.esm");
    private static readonly FormKey Marker = new(Game, 0x1C26C2);

    [Fact]
    public void AFormIdCarriesItsPluginsPlaceAndNamesItBack()
    {
        var masters = new PrevisNumbers([Master, Mod]);
        var key = new FormKey(Mod, 0x123);

        masters.Of(key).ShouldBe(0x0100_0123u);
        masters.Key(0x0100_0123u).ShouldBe(key);
        Should.Throw<ArgumentException>(() => masters.Key(0x0300_0001u));
    }

    [Fact]
    public void AStampIsTheDayPackedAsVanillasAre()
    {
        PrevisStamp.Of(new DateOnly(2015, 9, 4)).ShouldBe((ushort)0x1F24);
        PrevisStamp.Of(Day).ShouldBe((ushort)0x3595);
    }

    [Fact]
    public void CellsOfTwoPluginsWithTheSameIdEachGetTheirOwnFiles()
    {
        static PrevisCell Cell(uint id, string plugin) => new(id, plugin, null, [], [], [], [], Precombine: true, Previs: false);
        using var tree = new TempTree();
        using var made = new PrevisOutput(tree.Path("made"), PrevisBefore.None);

        var output = PrevisRun.Run("Previs.esp", [Cell(0x00DE24, "A.esm"), Cell(0x0100_DE24, "B.esm")], _ => null, made, cancel: TestContext.Current.CancellationToken);

        output.Cells.Select(c => c.FormId).ShouldBe([0x00DE24u, 0x0100_DE24u]);
    }

    [Fact]
    public void OutputOfAnotherPluginsCellWithTheSameIdIsRefused()
    {
        var numbers = new PrevisNumbers([Master, Mod]);

        Should.Throw<ArgumentException>(() => PrevisEdits.Of(numbers, [new FormKey(Mod, 0xDE24)], [new PrevisCellRecords(0xDE24, null, [], [], null)], Day, new HashSet<FormKey>()));
    }

    [Fact]
    public void EachBuiltCellCarriesOnlyWhatWasBuiltOfIt()
    {
        var numbers = new PrevisNumbers([Master, Mod]);
        var (both, side) = (new FormKey(Master, 0x10), new FormKey(Master, 0x11));
        var (a, b) = (new FormKey(Master, 0x20), new FormKey(Mod, 0x20));

        var records = PrevisEdits.Of(
            numbers, [both, side],
            [new PrevisCellRecords(0x10, [new PrevisMesh(0xABCD, [numbers.Of(a)])], [], [numbers.Of(b)], null), new PrevisCellRecords(0x11, null, [], [], numbers.Of(both))], Day, new HashSet<FormKey> { both, side });

        var rules = records.Actions.Cast<AddRule>().Select(r => r.Rule).ToList();
        rules.Select(r => r.Filter).ShouldBe([new FormIs(both), new FormIs(side)]);
        rules[0].Changes.Cast<CarryField>().Select(c => c.Field).ShouldBe(["PreCombinedFilesTimestamp", "CombinedMeshes", "CombinedMeshReferences", "PreVisFilesTimestamp", "PhysicsReferences"]);
        rules[1].Changes.Cast<CarryField>().Select(c => c.Field).ShouldBe(["PreVisFilesTimestamp", "PhysicsReferences", "InPreVisFileOf"]);
        var cells = records.Stored.Cast<ICellGetter>().ToList();
        cells.Select(c => c.FormKey).ShouldBe([both, side]);
        cells[0].CombinedMeshes.ShouldBe([0xABCDu]);
        cells[0].CombinedMeshReferences!.Select(r => (r.Reference.FormKey, r.CombinedMesh)).ShouldBe([(a, 0xABCDu)]);
        cells[0].PhysicsReferences!.Select(r => r.FormKey).ShouldBe([b]);
        (cells[0].PreCombinedFilesTimestamp, cells[0].PreVisFilesTimestamp).ShouldBe(((ushort?)0x3595, (ushort?)0x3595));
        cells[1].InPreVisFileOf.FormKey.ShouldBe(both);
        cells[1].PhysicsReferences!.Select(r => r.FormKey).ShouldBe([Marker]);
        cells[1].PreCombinedFilesTimestamp.ShouldBeNull();
    }

    [Fact]
    public void ACellNoPluginListsPrevisReferencesOfKeepsAnEmptyList()
    {
        var cell = new FormKey(Master, 0x10);

        var records = PrevisEdits.Of(new PrevisNumbers([Master]), [cell], [new PrevisCellRecords(0x10, null, [], [], null)], Day, new HashSet<FormKey>());

        records.Stored.Cast<ICellGetter>().ShouldHaveSingleItem().PhysicsReferences.ShouldBeEmpty();
    }

    [Fact]
    public void AnOutdoorCellIsExportedInItsWorldspaceNamingItsClustersCentreAndNothingItHolds()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(Game, Fallout4Release.Fallout4);
        var world = new Worldspace(master) { EditorID = "World" };
        master.Worldspaces.Add(world);
        var centre = new Cell(master) { Grid = new CellGrid { Point = new P2Int(0, 0) } };
        var lamp = new PlacedObject(master);
        var side = new Cell(master) { Grid = new CellGrid { Point = new P2Int(1, 0) }, Landscape = new Landscape(master), PhysicsReferences = [lamp.ToLink<IPlacedThingGetter>()] };
        side.Temporary.Add(lamp);
        world.SubCells.Add(new WorldspaceBlock { Items = [new WorldspaceSubBlock { Items = [centre, side] }] });
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        tree.File("plugins.txt", "*Fallout4.esm\n");
        var session = new ProjectSession(
            GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), Project.Of([], "Out"), tree.Path("project"), []);
        var numbers = new PrevisNumbers([Game]);
        var made = PrevisEdits.Of(numbers, [side.FormKey], [new PrevisCellRecords(numbers.Of(side.FormKey), null, [], [], numbers.Of(centre.FormKey))], Day, new HashSet<FormKey> { side.FormKey });

        var run = new LayerRun(PrevisTool.Made, "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        session.Generate("p", new GeneratedStep("Previs", EspWriter.Id, run, made.Actions) { Carried = made.Stored }).Problems.ShouldBeEmpty();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");

        using var plugin = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var written = plugin.Worldspaces.ShouldHaveSingleItem().SubCells.SelectMany(b => b.Items).SelectMany(b => b.Items).ShouldHaveSingleItem();
        (written.FormKey, written.Grid!.Point, written.InPreVisFileOf.FormKey).ShouldBe((side.FormKey, new P2Int(1, 0), centre.FormKey));
        (written.PreCombinedFilesTimestamp, written.PreVisFilesTimestamp).ShouldBe((null, 0x3595));
        written.PhysicsReferences.ShouldNotBeNull().Select(r => r.FormKey).ShouldBe([Marker]);
        written.Temporary.ShouldBeEmpty();
        written.Landscape.ShouldBeNull();
    }

    [Fact]
    public void ARunsStoredCellsAreReadBackForBothGames()
    {
        using var tree = new TempTree();
        var key = new FormKey(Master, 0x10);

        Fallout4RecordFiles.Write(GameRelease.Fallout4, [new Cell(key, Fallout4Release.Fallout4) { PreVisFilesTimestamp = 7 }], tree.Path("fallout"));
        SkyrimRecordFiles.Write(GameRelease.SkyrimSE, [new Mutagen.Bethesda.Skyrim.Cell(key, Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE) { WaterHeight = 7 }], tree.Path("skyrim"));

        var fallout = Fallout4RecordFiles.Read(tree.Path("fallout")).ShouldHaveSingleItem().ShouldBeAssignableTo<ICellGetter>()!;
        (fallout.FormKey, fallout.PreVisFilesTimestamp).ShouldBe((key, (ushort?)7));
        var skyrim = SkyrimRecordFiles.Read(tree.Path("skyrim")).ShouldHaveSingleItem().ShouldBeAssignableTo<Mutagen.Bethesda.Skyrim.ICellGetter>()!;
        (skyrim.FormKey, skyrim.WaterHeight).ShouldBe((key, 7f));
    }
}
