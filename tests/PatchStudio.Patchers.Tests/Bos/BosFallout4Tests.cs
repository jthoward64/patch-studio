// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Bos;

/// <summary>The Fallout 4 build where it differs from Skyrim's (docs/rule-syntax/bos.md, "Fallout 4 differences").</summary>
public sealed class BosFallout4Tests
{
    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);

    [Fact]
    public void OnlyTheLastPassingConditionalLineIsTriedAKeyIsOneFormAndAMaterialSwapKeyIsNotSimulated()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var bench = _master.Furniture.AddNew("Bench");
        var stool = _master.Furniture.AddNew("Stool");
        var table = _master.Furniture.AddNew("Table");
        _master.MaterialSwaps.AddNew("RustySwap");
        var town = _master.Locations.AddNew("TownLocation");
        var cell = new Cell(_master.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        cell.Location.SetTo(town);
        _master.Cells.Records.Add(new CellBlock
        {
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
        });
        PlacedObject Place(Furniture furniture)
        {
            var placed = new PlacedObject(_master.GetNextFormKey(), Fallout4Release.Fallout4) { Base = new FormLinkNullable<IPlaceableObjectGetter>(furniture.FormKey) };
            cell.Temporary.Add(placed);
            return placed;
        }
        var innChair = Place(chair);
        var innTable = Place(table);
        var modlist = new TestModlist(GameRelease.Fallout4, _master);
        // Skyrim would try the conditional section's first line once the last names nothing, and read Table as one of a comma key's two forms
        modlist.Files["A_SWAP.ini"] = """
            [Forms]
            Chair|Bench
            Table,Chair|Stool
            RustySwap|Stool
            [Forms|TownLocation]
            Chair|Stool
            Chair|Nowhere
            """;

        var layer = BuiltPatchers.Open("bos", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(innChair)).Select(e => e.Change).ShouldBe([new SetLink(RecordLink.BaseObject, bench.FormKey)]);
        layer.ExpandDeclared(modlist.Context(innTable)).ShouldBeEmpty();
        layer.Problems.Told().ShouldContain(p => p.StartsWith("material swap key", StringComparison.Ordinal));
        layer.Problems.SelectMany(p => p.Lines).Select(l => l.Path).Distinct().ShouldBe(["A_SWAP.ini"]);
        layer.Info.Stage.ShouldBe(new RuntimeStage(ExtenderMessage.F4seReferenceInit, "po3_BaseObjectSwapperF4.dll"));
    }

    [Fact]
    public void AReferenceIsSwappedToAMovableStatic()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var cart = _master.MovableStatics.AddNew("Cart");
        var cell = new Cell(_master.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "Yard", Flags = Cell.Flag.IsInteriorCell };
        _master.Cells.Records.Add(new CellBlock
        {
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
        });
        var placed = new PlacedObject(_master.GetNextFormKey(), Fallout4Release.Fallout4) { Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) };
        cell.Temporary.Add(placed);
        var modlist = new TestModlist(GameRelease.Fallout4, _master);
        modlist.Files["A_SWAP.ini"] = "[Forms]\nChair|Cart\n";

        var layer = BuiltPatchers.Open("bos", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(placed)).Select(e => e.Change).ShouldBe([new SetLink(RecordLink.BaseObject, cart.FormKey)]);
    }
}
