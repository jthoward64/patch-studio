// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Previsibine;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Previsibine;

/// <summary>previsibine run as a tool on a project, into a layer of files with a plugin of their own.</summary>
public sealed class PrevisToolTests
{
    [Fact]
    public void TheProjectsCellsAreBuiltIntoALayerWithAPluginMasteringWhatTheyName()
    {
        using var tree = new TempTree();
        var (session, hall, _) = Open(tree);
        session.Do([new AddRule(new Edit(hall, new SetName("Great Hall")))]).Problems.ShouldBeEmpty();

        if (Run(session, PrevisCells.Project) is not { } output)
        {
            return;
        }

        output.Records.Actions.ShouldBeEmpty();
        output.Files.List.Keys.ShouldBe(["Previsibine.esp", "Previsibine.cdx", $"vis/base.esm/{hall.ID:x8}.uvd", $"meshes/precombined/base.esm/{hall.ID:x8}_physics.nif"], ignoreOrder: true);
        (output.Run.Inputs!.Files.ContainsKey("base - geometry.csg"), output.Run.Inputs.Listings.ContainsKey("meshes")).ShouldBe((true, true));
        using var plugin = Written(tree, output);
        plugin.ModHeader.MasterReferences.Select(m => m.Master.FileName.String).ShouldBe(["Base.esm", "Mod.esp"]);
        var cell = plugin.Cells.Records.SelectMany(b => b.SubBlocks).SelectMany(s => s.Cells).ShouldHaveSingleItem();
        (cell.FormKey, cell.EditorID, cell.PreVisFilesTimestamp.HasValue).ShouldBe((hall, "Hall", true));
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
    public void AllBuildsEveryCellOfTheLoadOrder()
    {
        using var tree = new TempTree();
        var (session, hall, den) = Open(tree);

        if (Run(session, PrevisCells.All) is not { } output)
        {
            return;
        }

        using var plugin = Written(tree, output);
        plugin.Cells.Records.SelectMany(b => b.SubBlocks).SelectMany(s => s.Cells).Select(c => c.FormKey).ShouldBe([hall, den], ignoreOrder: true);
    }

    [Fact]
    public void BrokenBuildsTheCellsWhosePrecombinesTheLoadOrderBreaks()
    {
        using var tree = new TempTree();
        var (session, _, den) = Open(tree);

        if (Run(session, PrevisCells.Broken) is not { } output)
        {
            return;
        }

        using var plugin = Written(tree, output);
        plugin.Cells.Records.SelectMany(b => b.SubBlocks).SelectMany(s => s.Cells).Select(c => c.FormKey).ShouldBe([den]);
    }

    private static ToolOutput? Run(ProjectSession session, PrevisCells cells)
    {
        try
        {
            return new ToolRunner(session, Path.Combine(Path.GetDirectoryName(session.LayerRoot)!, "cache"))
                .Run(new PrevisTool("Previs", cells), cancel: TestContext.Current.CancellationToken);
        }
        catch (InvalidOperationException e) when (e.Message.Contains("no GPU", StringComparison.Ordinal))
        {
            Assert.Skip(e.Message);
            return null;
        }
    }

    private static IFallout4ModDisposableGetter Written(TempTree tree, ToolOutput output)
    {
        output.Files.CopyTo("Previsibine.esp", tree.Path("Previsibine.esp")).ShouldBeNull();
        return Fallout4Mod.CreateFromBinaryOverlay(tree.Path("Previsibine.esp"), Fallout4Release.Fallout4);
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
        return (new ProjectSession(data, Project.Of([]), tree.Path("project"), []), hall.FormKey, den.FormKey);
    }

    private static void Precombined(Cell cell, PlacedObject placed)
    {
        cell.PreCombinedFilesTimestamp = 0x3000;
        cell.CombinedMeshes = [0xABCD];
        cell.CombinedMeshReferences = [new CellCombinedMeshReference { Reference = placed.ToLink<IPlacedThingGetter>(), CombinedMesh = 0xABCD }];
    }
}
