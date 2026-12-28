// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Noggog;
using PatchStudio.Previsibine;
using Shouldly;

namespace PatchStudio.Core.Tests.Previsibine;

/// <summary>The plugin that ships previsibine's files, and the numbering its form ids follow.</summary>
public sealed class PrevisPluginTests
{
    private static readonly ModKey Patch = ModKey.FromFileName("Previs.esp");
    private static readonly DateOnly Day = new(2026, 12, 21);
    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Master.esm"), Fallout4Release.Fallout4);
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Mod.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void AFormIdCarriesItsPluginsPlaceAndNamesItBack()
    {
        var masters = new PrevisMasters([_master.ModKey, _mod.ModKey, Patch]);
        var key = new FormKey(_mod.ModKey, 0x123);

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

        var output = PrevisRun.Run("Previs.esp", [Cell(0x00DE24, "A.esm"), Cell(0x0100_DE24, "B.esm")], _ => null, tree.Path("made"), TestContext.Current.CancellationToken);

        output.Select(c => c.FormId).ShouldBe([0x00DE24u, 0x0100_DE24u]);
    }

    [Fact]
    public void OutputOfAnotherPluginsCellWithTheSameIdIsRefused()
    {
        var masters = new PrevisMasters([_master.ModKey, _mod.ModKey, Patch]);

        Should.Throw<ArgumentException>(() => PrevisPlugin.Write(
            masters, Links, [new FormKey(_mod.ModKey, 0xDE24)], [new PrevisCellRecords(0xDE24, null, [], [], null)], Day));
    }

    [Fact]
    public void EachBuiltCellIsOverriddenWithItsFieldsAndNothingItHolds()
    {
        var wall = new Static(_master) { Model = new Model { File = "Wall.nif" } };
        _master.Statics.Add(wall);
        var cell = new Cell(_master) { Flags = Cell.Flag.IsInteriorCell, EditorID = "Hall" };
        _master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [cell] }] });
        var a = new PlacedObject(_master) { Base = wall.ToNullableLink<IPlaceableObjectGetter>() };
        var b = new PlacedObject(_mod) { Base = wall.ToNullableLink<IPlaceableObjectGetter>() };
        cell.Temporary.Add(a);
        var over = new Cell(cell.FormKey, Fallout4Release.Fallout4) { Flags = cell.Flags, EditorID = "Hall" };
        over.Temporary.AddRange([new PlacedObject(a.FormKey, Fallout4Release.Fallout4) { Base = a.Base }, b]);
        _mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [over] }] });
        var masters = new PrevisMasters([_master.ModKey, _mod.ModKey, Patch]);
        var output = new[] { new PrevisCellRecords(masters.Of(cell.FormKey), [new PrevisMesh(0xABCD, [masters.Of(a.FormKey)])], [], [masters.Of(b.FormKey)], null) };

        using var tree = new TempTree();
        using var read = Read(tree, PrevisPlugin.Write(masters, Links, [cell.FormKey], output, Day));

        read.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([_master.ModKey, _mod.ModKey]);
        var written = read.Cells.Records.SelectMany(b => b.SubBlocks).SelectMany(s => s.Cells).Single();
        (written.FormKey, written.EditorID).ShouldBe((cell.FormKey, "Hall"));
        written.Persistent.ShouldBeEmpty();
        written.Temporary.ShouldBeEmpty();
        written.CombinedMeshes.ShouldBe([0xABCDu]);
        written.CombinedMeshReferences!.Select(r => (r.Reference.FormKey, r.CombinedMesh)).ShouldBe([(a.FormKey, 0xABCDu)]);
        written.PhysicsReferences!.Select(r => r.FormKey).ShouldBe([b.FormKey]);
        (written.PreCombinedFilesTimestamp, written.PreVisFilesTimestamp).ShouldBe(((ushort?)0x3595, (ushort?)0x3595));
        written.InPreVisFileOf.IsNull.ShouldBeTrue();
    }

    [Fact]
    public void AnExteriorSitsInTheWinningWorldspaceAloneAndNamesItsClustersCentre()
    {
        var world = new Worldspace(_master) { EditorID = "World" };
        _master.Worldspaces.Add(world);
        var centre = new Cell(_master) { Grid = new CellGrid { Point = new P2Int(0, 0) } };
        var side = new Cell(_master) { Grid = new CellGrid { Point = new P2Int(1, 0) } };
        world.SubCells.Add(new WorldspaceBlock { Items = [new WorldspaceSubBlock { Items = [centre, side] }] });
        side.Landscape = new Landscape(_master);
        side.NavigationMeshes.Add(new NavigationMesh(_master));
        _mod.Worldspaces.Add(new Worldspace(world.FormKey, Fallout4Release.Fallout4) { EditorID = "Edited" });
        world.TopCell = new Cell(_master);
        world.TopCell.Persistent.Add(new PlacedObject(_master));
        var masters = new PrevisMasters([_master.ModKey, _mod.ModKey, Patch]);
        var output = new[] { new PrevisCellRecords(masters.Of(side.FormKey), null, [], [], masters.Of(centre.FormKey)) };

        using var tree = new TempTree();
        using var read = Read(tree, PrevisPlugin.Write(masters, Links, [side.FormKey], output, Day));

        read.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([_master.ModKey, _mod.ModKey]);
        var ws = read.Worldspaces.Single();
        ws.EditorID.ShouldBe("Edited");
        (ws.TopCell?.Persistent ?? []).ShouldBeEmpty();
        var written = ws.SubCells.SelectMany(b => b.Items).SelectMany(s => s.Items).Single();
        (written.FormKey, written.Grid!.Point).ShouldBe((side.FormKey, new P2Int(1, 0)));
        written.InPreVisFileOf.FormKey.ShouldBe(centre.FormKey);
        written.Landscape.ShouldBeNull();
        written.NavigationMeshes.ShouldBeEmpty();
        (written.PreCombinedFilesTimestamp, written.PreVisFilesTimestamp).ShouldBe((null, 0x3595));
    }

    private ILinkCache<IFallout4Mod, IFallout4ModGetter> Links => new IFallout4ModGetter[] { _master, _mod }.ToImmutableLinkCache();

    private static IFallout4ModDisposableGetter Read(TempTree tree, byte[] bytes)
    {
        File.WriteAllBytes(tree.Path("Previs.esp"), bytes);
        return Fallout4Mod.CreateFromBinaryOverlay(tree.Path("Previs.esp"), Fallout4Release.Fallout4);
    }
}
