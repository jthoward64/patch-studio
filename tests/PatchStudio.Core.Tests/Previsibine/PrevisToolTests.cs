// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Previsibine;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Previsibine;

/// <summary>previsibine run as a tool on a project, into a layer of files and Edits.</summary>
public sealed class PrevisToolTests
{
    [Fact]
    public void TheProjectsCellsAreBuiltIntoALayerAndExportedInTheProjectsPluginBesideItsOtherEdits()
    {
        using var tree = new TempTree();
        var (session, hall, _) = Open(tree);
        session.Do([new AddRule(new Edit(hall, new SetName("Great Hall")))]).Problems.ShouldBeEmpty();

        if (Run(session, PrevisCells.Project) is not { } output)
        {
            return;
        }

        output.Files.List.Keys.ShouldBe(["My Patch.cdx", $"vis/base.esm/{hall.ID:x8}.uvd", $"meshes/precombined/base.esm/{hall.ID:x8}_physics.nif"], ignoreOrder: true);
        (output.Run.Inputs.Files.ContainsKey("base - geometry.csg"), output.Run.Inputs.Listings.ContainsKey("meshes")).ShouldBe((true, true));
        Take(session, output);
        ProjectFolder.Create(tree.Path("saved"), session.Project);
        var reopened = new ProjectSession(session.Records.Data, ProjectFolder.Load(tree.Path("saved")).Unwrap().Project, session.LayerRoot, []);

        foreach (var (open, folder) in new[] { (session, "out"), (reopened, "again") })
        {
            ExportRun.Write(open, ExportFormat.Plugin, new ExportFolder(tree.Path(folder))).Problems.ShouldBeEmpty();
            Directory.EnumerateFiles(tree.Path(folder), "*.es?").Select(Path.GetFileName).ShouldBe(["My Patch.esp"]);
            File.Exists(tree.Path($"{folder}/My Patch.cdx")).ShouldBeTrue();
            using var plugin = Fallout4Mod.CreateFromBinaryOverlay(tree.Path($"{folder}/My Patch.esp"), Fallout4Release.Fallout4);
            var cell = plugin.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem();
            (cell.FormKey, cell.EditorID, cell.Name?.String, cell.PreVisFilesTimestamp.HasValue).ShouldBe((hall, "Hall", "Great Hall", true));
        }
    }

    [Fact]
    public void ARebuiltCellShowsItsEditsUntilTheyChangeAndTheLayerIsStale()
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        var session = new ProjectSession(hall.Data, Project.Of([]), tree.Path("project"), []);
        void Move(FormKey reference, float to) => session.Do([new AddRule(new Edit(reference, new SetField(RecordField.PositionX, to)))]);
        Move(hall.Baked[0], 100);
        session.PrecombinedEdits.ShouldNotBeNull();

        if (Run(session, PrevisCells.Project) is not { } output)
        {
            return;
        }
        session.Generate("previs", output.Step());

        session.StalenessOf("previs").ShouldBe(Staleness.Fresh);
        session.PrecombinedEdits.ShouldBeNull();

        session.Activate(session.Project.Layers[0].Id);
        Move(hall.Baked[1], 200);
        session.StalenessOf("previs").Reasons.ShouldBe([StaleReason.Records]);
        session.PrecombinedEdits.ShouldNotBeNull().References.ShouldBe([hall.Baked[0], hall.Baked[1]], ignoreOrder: true);
    }

    [Fact]
    public void ACellNamingARecordTheProjectMadeIsBuilt()
    {
        using var tree = new TempTree();
        var (session, hall, _) = Open(tree);
        var made = new FormKey(ProjectRecords.Plugin, 0x900);
        session.Do([new CreateRecord("Location", made, "PS_Place"), new AddRule(new Edit(hall, new SetLink(RecordLink.Location, made)))]).Problems.ShouldBeEmpty();

        if (Run(session, PrevisCells.Project) is not { } output)
        {
            return;
        }

        output.Records.Stored.Select(r => r.FormKey).ShouldBe([hall]);
        output.Files.List.Keys.ShouldContain($"vis/base.esm/{hall.ID:x8}.uvd");
    }

    [Fact]
    public void ACellUsingAPluginOutsideTheLoadOrderIsAWarningUntilABuildSkipsNone()
    {
        using var tree = new TempTree();
        var (session, hall, den) = Open(tree);
        var gone = new FormKey(ModKey.FromFileName("Gone.esp"), 0x800);
        session.Do([new AddRule(new Edit(hall, new SetLink(RecordLink.Location, gone)))]);
        var skipped = new CellsSkipped("Previs", [hall], [gone.ModKey]);

        var log = new ToolLog();
        Should.Throw<NothingMadeException>(() => Run(session, PrevisCells.Project, log: log)).Why.ShouldBe([skipped]);
        log.Lines.ShouldBe([$"Skipped {hall}: needs Gone.esp"]);

        if (Run(session, PrevisCells.All) is not { } output)
        {
            return;
        }
        output.Records.Stored.Select(c => c.FormKey).ShouldBe([den]);
        Take(session, output);
        ProjectFolder.Create(tree.Path("saved"), session.Project);
        var reopened = new ProjectSession(session.Records.Data, ProjectFolder.Load(tree.Path("saved")).Unwrap().Project, session.LayerRoot, []);
        foreach (var open in new[] { session, reopened })
        {
            open.LayerProblems.Where(p => p.Problem is CellsSkipped).ShouldBe([("p", skipped)]);
        }

        session.Activate(session.Project.Layers[0].Id);
        session.Do([new AddRule(new Edit(hall, new SetLink(RecordLink.Location, null)))]);
        session.Rerun("p", Run(session, PrevisCells.All, "p")!.Step());
        session.LayerProblems.ShouldNotContain(p => p.Problem is CellsSkipped);
    }

    [Fact]
    public void ALayerIsOutOfDateOnceACellBelowChangesOrTheProjectsPluginHasAnotherName()
    {
        using var tree = new TempTree();
        var (session, hall, _) = Open(tree);
        session.Do([new AddRule(new Edit(hall, new SetName("Great Hall")))]).Problems.ShouldBeEmpty();
        if (Run(session, PrevisCells.Project) is not { } output)
        {
            return;
        }
        Take(session, output);
        IReadOnlyList<StaleReason> Reasons() => session.StalenessOf("p").Reasons;

        Reasons().ShouldBeEmpty();
        session.Rename("Other");
        Reasons().ShouldBe([StaleReason.PluginName]);
        session.Rename("My Patch");
        Reasons().ShouldBeEmpty();
        session.Activate(session.Project.Layers[0].Id);
        session.Do([new AddRule(new Edit(hall, new SetName("Small Hall")))]).Problems.ShouldBeEmpty();
        Reasons().ShouldBe([StaleReason.Records]);
    }

    [Fact]
    public void AllBuildsEveryCellOfTheLoadOrder()
    {
        using var tree = new TempTree();
        var (session, hall, den) = Open(tree);

        Run(session, PrevisCells.All)?.Records.Stored.Select(c => c.FormKey).ShouldBe([hall, den], ignoreOrder: true);
    }

    [Fact]
    public void BrokenBuildsTheCellsWhosePrecombinesTheLoadOrderBreaks()
    {
        using var tree = new TempTree();
        var (session, _, den) = Open(tree);

        Run(session, PrevisCells.Broken)?.Records.Stored.Select(c => c.FormKey).ShouldBe([den]);
    }

    private static void Take(ProjectSession session, ToolOutput output)
    {
        var step = output.Step();
        using var files = step.Hold();
        session.Generate("p", step).Problems.ShouldBeEmpty();
    }

    private static ToolOutput? Run(ProjectSession session, PrevisCells cells, string? again = null, ToolLog? log = null)
    {
        try
        {
            return new ToolRunner(session, Path.Combine(Path.GetDirectoryName(session.LayerRoot)!, "cache"))
                .Run(new PrevisTool("Previs", cells), again, log: log, cancel: TestContext.Current.CancellationToken);
        }
        catch (InvalidOperationException e) when (e.Message.Contains("no GPU", StringComparison.Ordinal))
        {
            Assert.Skip(e.Message);
            return null;
        }
    }

    // two interiors of Base.esm, both overridden by Mod.esp, a chair in the hall and in the den a precombined rock Mod.esp moves after the precombines
    private static (ProjectSession Session, FormKey Hall, FormKey Den) Open(TempTree tree)
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var chair = new Furniture(master) { EditorID = "Chair", Model = new Model { File = "Furniture\\Chair.nif" } };
        master.Furniture.Add(chair);
        var hall = new Cell(master) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell };
        hall.Temporary.Add(new PlacedObject(master) { Base = chair.ToNullableLink<IPlaceableObjectGetter>() });
        var rock = new Static(master) { EditorID = "Rock", Model = new Model { File = "Rocks\\Rock.nif" } };
        master.Statics.Add(rock);
        var stone = new PlacedObject(master) { Base = rock.ToNullableLink<IPlaceableObjectGetter>(), VersionControl = 0x2000 };
        var den = new Cell(master) { EditorID = "Den", Flags = Cell.Flag.IsInteriorCell, Temporary = [stone] };
        Precombined(den, stone);
        master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [hall, den] }] });
        var mod = new Fallout4Mod(ModKey.FromFileName("Mod.esp"), Fallout4Release.Fallout4);
        var copies = new[] { hall, den }.Select(c => new Cell(c.FormKey, Fallout4Release.Fallout4) { EditorID = c.EditorID, Flags = c.Flags }).ToList();
        var moved = new PlacedObject(stone.FormKey, Fallout4Release.Fallout4) { Base = stone.Base, Position = new(5, 0, 0), VersionControl = 0x3500 };
        copies[1].Temporary.Add(moved);
        Precombined(copies[1], moved);
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [.. copies] }] });
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        mod.WriteToBinary(tree.Path("game/Data/Mod.esp"));
        tree.File("plugins.txt", "*Base.esm\n*Mod.esp\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        return (new ProjectSession(data, Project.Of([], "My Patch"), tree.Path("project"), []), hall.FormKey, den.FormKey);
    }

    private static void Precombined(Cell cell, PlacedObject placed)
    {
        cell.PreCombinedFilesTimestamp = 0x3000;
        cell.CombinedMeshes = [0xABCD];
        cell.CombinedMeshReferences = [new CellCombinedMeshReference { Reference = placed.ToLink<IPlacedThingGetter>(), CombinedMesh = 0xABCD }];
    }
}
