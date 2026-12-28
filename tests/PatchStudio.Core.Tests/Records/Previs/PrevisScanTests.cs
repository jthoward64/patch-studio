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
        tree.File($"game/Data/Vis/Base.esm/{hall.FormKey.ID:x8}.uvd", "");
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
    [InlineData("parent", true)]
    [InlineData("link", true)]
    [InlineData("lod", false)]
    [InlineData("none", false)]
    public void AnOverrideGivingACombinedReferenceAnEnableParentOrLinkIsFoundButNotALodLink(string tie, bool found)
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var rock = new Static(master);
        master.Statics.Add(rock);
        var placed = new PlacedObject(master) { VersionControl = 0x2000, Base = rock.ToNullableLink<IPlaceableObjectGetter>() };
        var other = new PlacedObject(master) { VersionControl = 0x2000, Base = rock.ToNullableLink<IPlaceableObjectGetter>() };
        var hall = Hall(master.GetNextFormKey(), placed);
        hall.Temporary.Add(other);
        master.Cells.Records.Add(Block(hall));
        var mod = new Fallout4Mod(ModKey.FromFileName("Mod.esp"), Fallout4Release.Fallout4);
        var tied = placed.DeepCopy();
        var keyword = tie == "lod" ? new FormKey(ModKey.FromFileName("Fallout4.esm"), 0x195411) : master.GetNextFormKey();
        if (tie == "parent")
        {
            tied.EnableParent = new EnableParent { Reference = other.ToLink<IPlacedGetter>() };
        }
        else if (tie != "none")
        {
            tied.LinkedReferences.Add(new LinkedReferences { KeywordOrReference = keyword.ToLink<IKeywordLinkedReferenceGetter>(), Reference = other.ToLink<IPlacedGetter>() });
        }
        var over = Hall(hall.FormKey, tied);
        mod.Cells.Records.Add(Block(over));
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        mod.WriteToBinary(tree.Path("game/Data/Mod.esp"));
        tree.File("plugins.txt", "*Base.esm\n*Mod.esp\n");

        var faults = PrevisScan.Of(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))));

        faults.Where(f => f.Kind == PrevisFaultKind.NotCombinable).Select(f => (f.Blamed.FileName.String, f.Subject)).ShouldBe(found ? [("Mod.esp", (FormKey?)placed.FormKey)] : []);
    }

    [Theory]
    [InlineData(PrevisUncombined.Least, false, true)]
    [InlineData(PrevisUncombined.Least - 1, false, false)]
    [InlineData(PrevisUncombined.Least, true, false)]
    public void ManyCombinableReferencesAPluginAddsToACellBuiltWithoutItAreCounted(int added, bool known, bool found)
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var (rock, glow) = (new Static(master), new Static(master));
        master.Statics.Add(rock);
        master.Statics.Add(glow);
        var placed = new PlacedObject(master) { VersionControl = 0x2000, Base = rock.ToNullableLink<IPlaceableObjectGetter>() };
        var hall = Hall(master.GetNextFormKey(), placed);
        master.Cells.Records.Add(Block(hall));
        var city = new Fallout4Mod(ModKey.FromFileName("City.esp"), Fallout4Release.Fallout4);
        var over = Hall(hall.FormKey, placed);
        over.Temporary.Clear();
        PlacedObject Added(Static kind) => new(city) { Base = kind.ToNullableLink<IPlaceableObjectGetter>() };
        over.Temporary.AddRange(Enumerable.Range(0, added).Select(_ => Added(rock)));
        over.Temporary.AddRange(Enumerable.Range(0, 5).Select(_ => Added(glow)));
        var disabled = Added(rock);
        disabled.MajorRecordFlagsRaw |= 0x800;
        over.Temporary.Add(disabled);
        city.Cells.Records.Add(Block(over));
        tree.Dir("game/Data");
        master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        city.WriteToBinary(tree.Path("game/Data/City.esp"));
        var plugins = "*Base.esm\n*City.esp\n";
        if (known)
        {
            var built = new Fallout4Mod(ModKey.FromFileName("Previs.esp"), Fallout4Release.Fallout4);
            var rebuilt = Hall(hall.FormKey, placed);
            rebuilt.Temporary.Clear();
            rebuilt.PreCombinedFilesTimestamp = Built + 1;
            rebuilt.CombinedMeshReferences!.Add(new CellCombinedMeshReference { Reference = over.Temporary[0].ToLink<IPlacedThingGetter>(), CombinedMesh = Drawn });
            built.Cells.Records.Add(Block(rebuilt));
            built.WriteToBinary(tree.Path("game/Data/Previs.esp"));
            plugins += "*Previs.esp\n";
        }
        tree.File("plugins.txt", plugins);

        var faults = PrevisScan.Of(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))));

        faults.Where(f => f.Kind == PrevisFaultKind.Uncombined).ShouldBe(found ? [new PrevisFault(hall.FormKey, PrevisFaultKind.Uncombined, city.ModKey, Count: added)] : []);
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

    [Theory]
    [InlineData("Previs", PrevisFaultKind.PrevisOlder)]
    [InlineData("City", null)]
    [InlineData(null, PrevisFaultKind.PrevisMissing)]
    public void AClustersPrevisIsHeldToTheVersionOfTheModThatInstallsIt(string? tomeIn, PrevisFaultKind? expected)
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var rock = new Static(master);
        master.Statics.Add(rock);
        var placed = new PlacedObject(master) { VersionControl = 0x2000, Base = rock.ToNullableLink<IPlaceableObjectGetter>() };
        var centre = master.GetNextFormKey();
        Cell Seen(FormKey key, ushort built)
        {
            var cell = Hall(key, placed);
            cell.CombinedMeshes = [Drawn];
            cell.PreCombinedFilesTimestamp = cell.PreVisFilesTimestamp = built;
            cell.InPreVisFileOf.SetTo(centre);
            cell.Temporary.Clear();
            return cell;
        }
        var hall = Seen(master.GetNextFormKey(), Built);
        hall.Temporary.Add(placed);
        master.Cells.Records.Add(Block(hall));
        var ini = TestMo2.Instance(tree, "+City\n+Previs\n+Hall\n", game: "Fallout 4");
        tree.File("MO2/profiles/P/plugins.txt", "*Base.esm\n*Previs.esp\n*City.esp\n");
        foreach (var (mod, plugin, built) in new[] { ("Previs", "Previs.esp", (ushort)0x3100), ("City", "City.esp", (ushort)0x3200) })
        {
            var over = new Fallout4Mod(ModKey.FromFileName(plugin), Fallout4Release.Fallout4);
            over.Cells.Records.Add(Block(Seen(hall.FormKey, built)));
            tree.Dir($"MO2/mods/{mod}");
            over.WriteToBinary(tree.Path($"MO2/mods/{mod}/{plugin}"));
        }
        tree.Dir("MO2/mods/Hall");
        master.WriteToBinary(tree.Path("MO2/mods/Hall/Base.esm"));
        tree.File($"MO2/mods/City/meshes/precombined/Base.esm/{hall.FormKey.ID:x8}_{Drawn:x8}_oc.nif", "");
        if (tomeIn is not null)
        {
            tree.File($"MO2/mods/{tomeIn}/Vis/Base.esm/{centre.ID:x8}.uvd", "");
        }

        var faults = PrevisScan.Of(GameData.Load(new Mo2Profile(ini, "P").Open()));

        faults.Select(f => ((PrevisFaultKind?)f.Kind, f.Cell, f.Blamed.FileName.String)).ShouldBe(expected is null ? [] : [(expected, hall.FormKey, "City.esp")]);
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
