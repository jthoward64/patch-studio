// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using NiflySharp;
using NiflySharp.Blocks;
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

    [Fact]
    public void ModelsInArchivesAreCombinedAsLooseOnesAre()
    {
        using var tree = new TempTree();
        TestBa2.Write(Path.Combine(tree.Dir("game/Data"), "Base - Main.ba2"), [("Meshes\\Rocks\\box.nif", Slab())]);
        var (session, _, den) = Open(tree, "box.nif");

        if (Run(session, PrevisCells.Broken) is not { } output)
        {
            return;
        }

        var cell = output.Records.Stored.ShouldHaveSingleItem().ShouldBeAssignableTo<ICellGetter>().ShouldNotBeNull();
        cell.FormKey.ShouldBe(den);
        cell.CombinedMeshReferences.ShouldHaveSingleItem();
        output.Files.List.Keys.ShouldContain(f => f.StartsWith($"meshes/precombined/base.esm/{den.ID:x8}_", StringComparison.OrdinalIgnoreCase) && f.EndsWith("_oc.nif", StringComparison.OrdinalIgnoreCase));
        output.Run.Inputs.Files.ShouldContainKey("base - main.ba2");
        output.Run.Inputs.Files["base - main.ba2"].ShouldNotBeEmpty();
    }

    [Fact]
    public void ABuildAgainKeepsTheFilesOfCellsThatDidNotChange()
    {
        using var tree = new TempTree();
        var (session, hall, den) = Open(tree);
        if (Run(session, PrevisCells.All) is not { } output)
        {
            return;
        }
        Take(session, output);
        var (hallTome, denTome) = ($"Kept vis\\base.esm\\{hall.ID:x8}.uvd", $"Kept vis\\base.esm\\{den.ID:x8}.uvd");

        var log = new ToolLog();
        var same = Run(session, PrevisCells.All, "p", log)!;

        log.Lines.ShouldContain(hallTome, StringComparer.OrdinalIgnoreCase);
        log.Lines.ShouldContain(denTome, StringComparer.OrdinalIgnoreCase);
        same.Files.List.ToDictionary(f => f.Key, f => f.Value.Sha256).ShouldBe(output.Files.List.ToDictionary(f => f.Key, f => f.Value.Sha256), ignoreOrder: true);
        session.Rerun("p", same.Step());

        session.Activate(session.Project.Layers[0].Id);
        session.Do([new AddRule(new Edit(ChairIn(tree, hall), new SetField(RecordField.PositionX, 50)))]).Problems.ShouldBeEmpty();
        var after = new ToolLog();
        Run(session, PrevisCells.All, "p", after)!.Files.List.Keys.ShouldBe(output.Files.List.Keys, ignoreOrder: true);

        after.Lines.ShouldContain(denTome, StringComparer.OrdinalIgnoreCase);
        after.Lines.ShouldNotContain(hallTome, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void AStoppedBuildIsKeptAsideUntilTheNextOneEnds()
    {
        using var tree = new TempTree();
        var (session, hall, den) = Open(tree);
        using var stop = new CancellationTokenSource();
        var log = new ToolLog();
        var tome = "";
        log.Added += (_, _) =>
        {
            if (log.Lines.FirstOrDefault(l => l.StartsWith("vis", StringComparison.Ordinal)) is { } first)
            {
                Interlocked.CompareExchange(ref tome, first, "");
                stop.Cancel();
            }
        };
        var left = Path.Combine(session.KeptOf(null)!, "previsibine");

        var stopped = Should.Throw<Exception>(() => new ToolRunner(session, tree.Path("cache")).Run(new PrevisTool("Previs", PrevisCells.All), log: log, cancel: stop.Token));
        Assert.SkipWhen(NoGpu(stopped), stopped.Message);
        stopped.ShouldBeAssignableTo<OperationCanceledException>();

        Directory.EnumerateFiles(Path.Combine(left, "files"), "*", SearchOption.AllDirectories).ShouldNotBeEmpty();
        session.DropBuildData(session.Project);
        var next = new ToolLog();
        if (Run(session, PrevisCells.All, log: next) is not { } output)
        {
            return;
        }
        next.Lines.ShouldContain("Continuing from a build that was stopped");
        next.Lines.ShouldContain($"Kept {tome}");
        output.Files.List.Keys.ShouldContain($"vis/base.esm/{hall.ID:x8}.uvd");
        output.Files.List.Keys.ShouldContain($"vis/base.esm/{den.ID:x8}.uvd");
        Directory.Exists(left).ShouldBeFalse();
    }

    [Fact]
    public void AProjectThatCachesNoBuildDataBuildsEverythingEachTime()
    {
        using var tree = new TempTree();
        var (session, _, _) = Open(tree);
        if (Run(session, PrevisCells.All) is not { } output)
        {
            return;
        }
        Take(session, output);
        session.Edit(p => p with { CacheBuildData = false });
        var log = new ToolLog();

        var again = Run(session, PrevisCells.All, "p", log)!;

        log.Lines.ShouldNotContain(l => l.StartsWith("Kept ", StringComparison.Ordinal));
        again.Step().Hold().Dispose();
        again.State.Count.ShouldBe(0);
        session.DropBuildData(session.Project);
        Directory.EnumerateFileSystemEntries(session.BuildData!.Root).ShouldBeEmpty();
    }

    private static FormKey ChairIn(TempTree tree, FormKey hall)
    {
        using var plugin = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("game/Data/Base.esm"), Fallout4Release.Fallout4);
        return plugin.EnumerateMajorRecords<ICellGetter>().Single(c => c.FormKey == hall).Temporary.Single().FormKey;
    }

    private static void Take(ProjectSession session, ToolOutput output)
    {
        var step = output.Step();
        using var files = step.Hold();
        session.Generate("p", step).Problems.ShouldBeEmpty();
    }

    private static bool NoGpu(Exception e) => e is ToolFailedException && e.Message.Contains("no GPU", StringComparison.Ordinal);

    private static ToolOutput? Run(ProjectSession session, PrevisCells cells, string? again = null, ToolLog? log = null)
    {
        try
        {
            return new ToolRunner(session, Path.Combine(Path.GetDirectoryName(session.LayerRoot)!, "cache"))
                .Run(new PrevisTool("Previs", cells), again, log: log, cancel: TestContext.Current.CancellationToken);
        }
        catch (ToolFailedException e) when (NoGpu(e))
        {
            Assert.Skip(e.Message);
            return null;
        }
    }

    // two interiors of Base.esm, both overridden by Mod.esp, a chair in the hall and in the den a precombined rock Mod.esp moves after the precombines
    private static (ProjectSession Session, FormKey Hall, FormKey Den) Open(TempTree tree, string rockModel = "Rock.nif")
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var chair = new Furniture(master) { EditorID = "Chair", Model = new Model { File = "Furniture\\Chair.nif" } };
        master.Furniture.Add(chair);
        var hall = new Cell(master) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell };
        hall.Temporary.Add(new PlacedObject(master) { Base = chair.ToNullableLink<IPlaceableObjectGetter>() });
        var rock = new Static(master) { EditorID = "Rock", Model = new Model { File = $"Rocks\\{rockModel}" } };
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
        return (new ProjectSession(data, Project.Of([], "My Patch"), tree.Path("project"), [], options: SessionOptions.Default with { Caches = tree.Path("caches") }), hall.FormKey, den.FormKey);
    }

    private static void Precombined(Cell cell, PlacedObject placed)
    {
        cell.PreCombinedFilesTimestamp = 0x3000;
        cell.CombinedMeshes = [0xABCD];
        cell.CombinedMeshReferences = [new CellCombinedMeshReference { Reference = placed.ToLink<IPlacedThingGetter>(), CombinedMesh = 0xABCD }];
    }

    private static byte[] Slab()
    {
        var nif = new NifFile();
        nif.Create(NiVersion.GetFO4(), withRootNode: true);
        var shape = new BSTriShape(
            NiVersion.GetFO4(), [new(-64, -64, 0), new(64, -64, 0), new(64, 64, 0), new(-64, 64, 0)], [new(0, 1, 2), new(0, 2, 3)],
            [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], [Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ])
        {
            Name = new NiStringRef("Slab"),
            IsSkinned = false,
            ShaderPropertyRef = new NiBlockRef<BSShaderProperty>(nif.AddBlock(new BSLightingShaderProperty())),
        };
        nif.Blocks.OfType<NiNode>().Single().Children.AddBlockRef(nif.AddBlock(shape));
        using var stream = new MemoryStream();
        nif.Save(stream);
        return stream.ToArray();
    }
}
