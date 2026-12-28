// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Records.Previs;
using Shouldly;

namespace PatchStudio.Core.Tests.Records.Previs;

public sealed class PrevisScanTests
{
    private const ushort Built = 0x3000;
    private const uint Drawn = 0xABCD;
    private const uint Lost = 0xEF01;

    [Fact]
    public void AnOverrideNewerThanTheCellsPrecombinesAndAMeshNoFileGivesAreFoundInTheLoadOrder()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var rock = new Static(master) { EditorID = "Rock", Model = new Model { File = "Rocks\\Rock.nif" } };
        master.Statics.Add(rock);
        var placed = new PlacedObject(master) { Base = rock.ToNullableLink<IPlaceableObjectGetter>(), VersionControl = 0x2000 };
        var hall = Hall(master.GetNextFormKey(), placed);
        master.Cells.Records.Add(Block(hall));
        var mod = new Fallout4Mod(ModKey.FromFileName("Mod.esp"), Fallout4Release.Fallout4);
        mod.Cells.Records.Add(Block(Hall(hall.FormKey, new PlacedObject(placed.FormKey, Fallout4Release.Fallout4) { Base = placed.Base, VersionControl = 0x3500 })));
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        mod.WriteToBinary(tree.Path("game/Data/Mod.esp"));
        tree.File($"game/Data/meshes/precombined/Base.esm/{hall.FormKey.ID:x8}_{Drawn:x8}_oc.nif", "");
        tree.File("plugins.txt", "*Base.esm\n*Mod.esp\n");

        var faults = PrevisScan.Of(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))));

        faults.Select(f => (f.Kind, f.Blamed.FileName.String, f.Subject, f.Mesh)).ShouldBe(
        [
            (PrevisFaultKind.TurnedOffByGame, "Mod.esp", placed.FormKey, null),
            (PrevisFaultKind.MeshMissing, "Base.esm", null, $"meshes/precombined/Base.esm/{hall.FormKey.ID:x8}_{Lost:x8}_oc.nif"),
        ], ignoreOrder: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnEmptyListOfPrecombinesIsToldFromNoneWhichTakesThoseFromBelow(bool empty)
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var hall = Hall(master.GetNextFormKey(), new PlacedObject(master));
        master.Cells.Records.Add(Block(hall));
        var mod = new Fallout4Mod(ModKey.FromFileName("Mod.esp"), Fallout4Release.Fallout4);
        var over = new Cell(hall.FormKey, Fallout4Release.Fallout4) { Flags = hall.Flags, PreCombinedFilesTimestamp = Built };
        if (empty)
        {
            (over.CombinedMeshes, over.CombinedMeshReferences) = ([], []);
        }
        mod.Cells.Records.Add(Block(over));
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        mod.WriteToBinary(tree.Path("game/Data/Mod.esp"));
        tree.File("plugins.txt", "*Base.esm\n*Mod.esp\n");

        var faults = PrevisScan.Of(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))));

        faults.Any(f => f.Kind == PrevisFaultKind.ReferencesFromBelow).ShouldBe(!empty);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AReferenceLeftDeletedIsFoundInTheCellsPrevis(bool restored)
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var lamp = new PlacedObject(master);
        var hall = Watched(master.GetNextFormKey(), lamp);
        master.Cells.Records.Add(Block(hall));
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        foreach (var (name, deleted) in new[] { ("Mod.esp", true), ("Fix.esp", !restored) })
        {
            var mod = new Fallout4Mod(ModKey.FromFileName(name), Fallout4Release.Fallout4);
            mod.Cells.Records.Add(Block(Watched(hall.FormKey, new PlacedObject(lamp.FormKey, Fallout4Release.Fallout4) { IsDeleted = deleted })));
            mod.WriteToBinary(tree.Path($"game/Data/{name}"));
        }
        tree.File("plugins.txt", "*Base.esm\n*Mod.esp\n*Fix.esp\n");

        var faults = PrevisScan.Of(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))));

        faults.Select(f => (f.Kind, f.Blamed.FileName.String, f.Subject)).ShouldBe(restored ? [] : [(PrevisFaultKind.DeletedInPrevis, "Fix.esp", (FormKey?)lamp.FormKey)]);
    }

    [Theory]
    [InlineData("Patch", true)]
    [InlineData("Hall", false)]
    public void AMeshIsHeldToTheVersionOfTheModThatInstallsIt(string patchIn, bool differs)
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var placed = new PlacedObject(master);
        var hall = Hall(master.GetNextFormKey(), placed);
        master.Cells.Records.Add(Block(hall));
        var patch = new Fallout4Mod(ModKey.FromFileName("Patch.esp"), Fallout4Release.Fallout4);
        var over = Hall(hall.FormKey, new PlacedObject(patch));
        over.CombinedMeshReferences!.Add(new CellCombinedMeshReference { Reference = placed.ToLink<IPlacedThingGetter>(), CombinedMesh = Drawn });
        patch.Cells.Records.Add(Block(over));
        var ini = TestMo2.Instance(tree, "+Patch\n+Hall\n", game: "Fallout 4");
        tree.File("MO2/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        tree.Dir("MO2/mods/Hall");
        tree.Dir("MO2/mods/Patch");
        master.WriteToBinary(tree.Path("MO2/mods/Hall/Base.esm"));
        patch.WriteToBinary(tree.Path($"MO2/mods/{patchIn}/Patch.esp"));
        tree.File($"MO2/mods/Hall/meshes/precombined/Base.esm/{hall.FormKey.ID:x8}_{Drawn:x8}_oc.nif", "");

        var faults = PrevisScan.Of(GameData.Load(new Mo2Profile(ini, "P").Open()));

        faults.Where(f => f.Kind == PrevisFaultKind.ReferencesDiffer).Select(f => (f.Blamed.FileName.String, f.Mesh))
            .ShouldBe(differs ? [("Patch.esp", $"meshes/precombined/Base.esm/{hall.FormKey.ID:x8}_{Drawn:x8}_oc.nif")] : []);
    }

    private static Cell Watched(FormKey key, PlacedObject lamp) => new(key, Fallout4Release.Fallout4)
    {
        Flags = Cell.Flag.IsInteriorCell,
        PreVisFilesTimestamp = Built,
        PhysicsReferences = [lamp.ToLink<IPlacedThingGetter>()],
        Temporary = [lamp],
    };

    private static Cell Hall(FormKey key, PlacedObject placed) => new(key, Fallout4Release.Fallout4)
    {
        EditorID = "Hall",
        Flags = Cell.Flag.IsInteriorCell,
        PreCombinedFilesTimestamp = Built,
        CombinedMeshes = [Drawn, Lost],
        CombinedMeshReferences = [new CellCombinedMeshReference { Reference = placed.ToLink<IPlacedThingGetter>(), CombinedMesh = Drawn }],
        Temporary = [placed],
    };

    private static CellBlock Block(Cell cell) => new() { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [cell] }] };
}
