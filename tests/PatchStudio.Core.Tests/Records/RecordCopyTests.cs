// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordCopyTests
{
    private static readonly FormKey Location = FormKey.Factory("000900:Base.esm");

    [Fact]
    public void CopiesASkyrimCellAndWorldspaceWithoutTheirChildren()
    {
        using var tree = new TempTree();
        var master = new Skyrim.SkyrimMod(ModKey.FromFileName("Base.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var interior = new Skyrim.Cell(master) { EditorID = "Inside", Flags = Skyrim.Cell.Flag.IsInteriorCell, Landscape = new Skyrim.Landscape(master) };
        interior.Location.SetTo(Location);
        interior.Persistent.Add(new Skyrim.PlacedObject(master));
        interior.Temporary.Add(new Skyrim.PlacedObject(master));
        interior.NavigationMeshes.Add(new Skyrim.NavigationMesh(master));
        master.Cells.Records.Add(new Skyrim.CellBlock { BlockNumber = 0, SubBlocks = [new Skyrim.CellSubBlock { BlockNumber = 0, Cells = [interior] }] });
        var world = new Skyrim.Worldspace(master) { EditorID = "World", TopCell = new Skyrim.Cell(master) };
        world.SubCells.Add(new Skyrim.WorldspaceBlock { Items = [new Skyrim.WorldspaceSubBlock { Items = [new Skyrim.Cell(master) { Grid = new Skyrim.CellGrid() }] }] });
        master.Worldspaces.Add(world);
        var path = tree.Path("Base.esm");
        Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(master, path);
        using var read = Skyrim.SkyrimMod.CreateFromBinaryOverlay(path, Skyrim.SkyrimRelease.SkyrimSE);

        var cell = RecordCopy.WithoutChildren(read.EnumerateMajorRecords<Skyrim.ICellGetter>().Single(c => c.EditorID == "Inside")).ShouldBeAssignableTo<Skyrim.ICellGetter>()!;
        var worldspace = RecordCopy.WithoutChildren(read.Worldspaces.Single()).ShouldBeAssignableTo<Skyrim.IWorldspaceGetter>()!;

        (cell.FormKey, cell.EditorID, cell.Location.FormKey, cell.Flags).ShouldBe((interior.FormKey, "Inside", Location, Skyrim.Cell.Flag.IsInteriorCell));
        (cell.Persistent.Count, cell.Temporary.Count, cell.NavigationMeshes.Count, cell.Landscape).ShouldBe((0, 0, 0, null));
        (worldspace.FormKey, worldspace.EditorID, worldspace.SubCells.Count, worldspace.TopCell).ShouldBe((world.FormKey, "World", 0, null));
        cell.EnumerateMajorRecords().ShouldBeEmpty();
        worldspace.EnumerateMajorRecords().ShouldBeEmpty();
    }

    [Fact]
    public void CopiesAFallout4CellAndWorldspaceWithoutTheirChildren()
    {
        using var tree = new TempTree();
        var master = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var interior = new Fallout4.Cell(master) { EditorID = "Inside", Flags = Fallout4.Cell.Flag.IsInteriorCell, Landscape = new Fallout4.Landscape(master) };
        interior.Location.SetTo(Location);
        interior.Persistent.Add(new Fallout4.PlacedObject(master));
        interior.Temporary.Add(new Fallout4.PlacedObject(master));
        interior.NavigationMeshes.Add(new Fallout4.NavigationMesh(master));
        master.Cells.Records.Add(new Fallout4.CellBlock { BlockNumber = 0, SubBlocks = [new Fallout4.CellSubBlock { BlockNumber = 0, Cells = [interior] }] });
        var world = new Fallout4.Worldspace(master) { EditorID = "World", TopCell = new Fallout4.Cell(master) };
        world.SubCells.Add(new Fallout4.WorldspaceBlock { Items = [new Fallout4.WorldspaceSubBlock { Items = [new Fallout4.Cell(master) { Grid = new Fallout4.CellGrid() }] }] });
        master.Worldspaces.Add(world);
        var path = tree.Path("Base.esm");
        Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(master, path);
        using var read = Fallout4.Fallout4Mod.CreateFromBinaryOverlay(path, Fallout4.Fallout4Release.Fallout4);

        var cell = RecordCopy.WithoutChildren(read.EnumerateMajorRecords<Fallout4.ICellGetter>().Single(c => c.EditorID == "Inside")).ShouldBeAssignableTo<Fallout4.ICellGetter>()!;
        var worldspace = RecordCopy.WithoutChildren(read.Worldspaces.Single()).ShouldBeAssignableTo<Fallout4.IWorldspaceGetter>()!;

        (cell.FormKey, cell.EditorID, cell.Location.FormKey, cell.Flags).ShouldBe((interior.FormKey, "Inside", Location, Fallout4.Cell.Flag.IsInteriorCell));
        (cell.Persistent.Count, cell.Temporary.Count, cell.NavigationMeshes.Count, cell.Landscape).ShouldBe((0, 0, 0, null));
        (worldspace.FormKey, worldspace.EditorID, worldspace.SubCells.Count, worldspace.TopCell).ShouldBe((world.FormKey, "World", 0, null));
        cell.EnumerateMajorRecords().ShouldBeEmpty();
        worldspace.EnumerateMajorRecords().ShouldBeEmpty();
    }

    [Fact]
    public void CopiesOtherRecordsWhole()
    {
        var mod = new Skyrim.SkyrimMod(ModKey.FromFileName("Base.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var armor = mod.Armors.AddNew("Cuirass");
        armor.Keywords = [FormKey.Factory("000901:Base.esm").ToLink<Skyrim.IKeywordGetter>()];

        var copy = RecordCopy.WithoutChildren(armor).ShouldBeAssignableTo<Skyrim.IArmorGetter>()!;

        copy.ShouldNotBeSameAs(armor);
        ((Skyrim.IArmorGetter)armor).Equals(copy).ShouldBeTrue();
    }
}
