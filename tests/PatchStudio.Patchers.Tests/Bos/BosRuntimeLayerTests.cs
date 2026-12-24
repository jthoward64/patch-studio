// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Bos;

public sealed class BosRuntimeLayerTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void SwapsMovesScalesAndDisablesReferencesInBossOrderDecidingConditionsByWhereTheyArePlaced()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var bench = _master.Furniture.AddNew("Bench");
        var stool = _master.Furniture.AddNew("Stool");
        var town = _master.Locations.AddNew("TownLocation");
        var inn = Cell("InnCell", town);
        var innChair = Place(inn, chair);
        var namedChair = Place(inn, chair);
        var luckyChair = Place(inn, chair);
        var world = _master.Worldspaces.AddNew("World");
        var field = new Cell(_master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Field", Grid = new CellGrid { Point = new P2Int(1, 1) } };
        var fieldChair = Place(field, chair);
        world.SubCells.Add(new WorldspaceBlock
        {
            GroupType = GroupTypeEnum.ExteriorCellBlock,
            Items = [new WorldspaceSubBlock { GroupType = GroupTypeEnum.ExteriorCellSubBlock, Items = [field] }],
        });
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_SWAP.ini"] = $"""
            [Forms]
            Chair|Bench
            [References]
            {Id(namedChair)}|Stool
            {Id(luckyChair)}|Bench|NONE|chance(50)
            [Forms|TownLocation]
            Chair|Stool|pos(1,2,3),flags(0x00000800)
            [Transforms]
            {Id(fieldChair)}|scaleA(150)
            Chair|scaleA(200)
            """;
        var layer = BuiltPatchers.Open("bos", modlist).RuntimeLayers.ShouldHaveSingleItem();
        IEnumerable<Change> Changes(PlacedObject reference) => layer.ExpandDeclared(modlist.Context(reference)).Select(e => e.Change);

        Changes(innChair).ShouldBe(
        [
            new SetLink(RecordLink.BaseObject, stool.FormKey),
            new SetField(RecordField.PositionX, 1),
            new SetField(RecordField.PositionY, 2),
            new SetField(RecordField.PositionZ, 3),
            new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true),
        ], ignoreOrder: true);
        Changes(namedChair).ShouldBe([new SetLink(RecordLink.BaseObject, stool.FormKey), new SetField(RecordField.Scale, 2)], ignoreOrder: true);
        Changes(fieldChair).ShouldBe([new SetLink(RecordLink.BaseObject, bench.FormKey), new SetField(RecordField.Scale, 1.5)], ignoreOrder: true);
        Changes(luckyChair).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
        layer.Rules.Select(r => r.Source!.Line).ShouldBe([2, 4, 5, 7, 9, 10]);
        // BOS applies one swap and one set of properties, so the lines it passes over give way whole to the one it applies
        layer.Matches(modlist.Context(innChair)).ShouldBe(
        [
            new RuleMatch(Line(2), [new(new SetLink(RecordLink.BaseObject, bench.FormKey), Line(7))]),
            new RuleMatch(Line(10), [new(new SetField(RecordField.Scale, 2), Line(7))]),
            new RuleMatch(Line(7), [.. Moved(stool).Select(c => new MatchedChange(c))]),
        ], RuleMatchComparer.Instance);
        layer.Matches(modlist.Context(namedChair)).ShouldBe(
        [
            new RuleMatch(Line(2), [new(new SetLink(RecordLink.BaseObject, bench.FormKey), Line(4))]),
            new RuleMatch(Line(7), [.. Moved(stool).Select(c => new MatchedChange(c, Line(4)))]),
            new RuleMatch(Line(4), [new(new SetLink(RecordLink.BaseObject, stool.FormKey))]),
            new RuleMatch(Line(10), [new(new SetField(RecordField.Scale, 2))]),
        ], RuleMatchComparer.Instance);
        layer.Matches(modlist.Context(luckyChair)).ShouldBe(
        [
            new RuleMatch(Line(2), [new(new SetLink(RecordLink.BaseObject, bench.FormKey), Line(7))]),
            new RuleMatch(Line(5), [new(new SetLink(RecordLink.BaseObject, bench.FormKey))], Decided: false, new RuleRoll(50, [])),
            new RuleMatch(Line(7), [.. Moved(stool).Select(c => new MatchedChange(c))], Decided: false, new RuleRoll(100, [])),
            new RuleMatch(Line(10), [new(new SetField(RecordField.Scale, 2))], Decided: false, new RuleRoll(100, [])),
        ], RuleMatchComparer.Instance);
    }

    [Fact]
    public void LinesAfterAHeaderWithoutItsBracketFallInASectionBosDoesNotKnowNotTheOneBefore()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var stool = _master.Furniture.AddNew("Stool");
        var bench = _master.Furniture.AddNew("Bench");
        var inn = Cell("InnCell", _master.Locations.AddNew("TownLocation"));
        var placed = Place(inn, chair);
        var benched = Place(inn, bench);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        modlist.Binary[Po3Tweaks.Path] = [];
        modlist.Files["A_SWAP.ini"] = """
            [Forms]
            Bench|Stool
            [Transforms
            Chair|Stool
            """;
        var layer = BuiltPatchers.Open("bos", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(placed)).ShouldBeEmpty();
        layer.ExpandDeclared(modlist.Context(benched)).Select(e => e.Change).ShouldBe([new SetLink(RecordLink.BaseObject, stool.FormKey)]);
    }

    [Fact]
    public void WritesSwapsTransformsAndStartingDisabledThatReadBackToTheSameChanges()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var stool = _master.Furniture.AddNew("Stool");
        var town = _master.Locations.AddNew("TownLocation");
        var inn = Cell("InnCell", town);
        var moved = Place(inn, chair);
        var turned = Place(inn, chair);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        var writer = BuiltPatchers.Open("bos", modlist).Writers.ShouldHaveSingleItem();
        Change[] changes =
        [
            new SetLink(RecordLink.BaseObject, stool.FormKey),
            new SetField(RecordField.PositionX, 5),
            new SetField(RecordField.Scale, 1.5),
            new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true),
        ];
        Edit[] edits = [.. changes.Select(c => new Edit(moved.FormKey, c)), new(turned.FormKey, new SetField(RecordField.RotationZ, Math.PI / 2))];
        var records = new[] { moved, turned }.ToDictionary(r => r.FormKey, modlist.Context);
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        output.Lines("Out_SWAP.ini").ShouldContain($"0x{turned.FormKey.ID:X}~Skyrim.esm|rot(0,0,90)");
        var reread = new TestModlist(GameRelease.SkyrimSE, _master);
        reread.Files["Out_SWAP.ini"] = File.ReadAllText(Path.Combine(output.Root, "Out_SWAP.ini"));
        var layer = BuiltPatchers.Open("bos", reread).RuntimeLayers.ShouldHaveSingleItem();
        layer.ExpandDeclared(reread.Context(moved)).Select(e => e.Change).ShouldBe(
            [.. changes, new SetField(RecordField.PositionY, 0), new SetField(RecordField.PositionZ, 0)], ignoreOrder: true);
    }

    [Theory]
    [InlineData("A~B.esp", false)]
    [InlineData("A, B.esp", true)]
    public void ASwapToAFormOfAPluginWithATildeInItsNameCannotBeWritten(string plugin, bool written)
    {
        var placed = Place(Cell("InnCell", _master.Locations.AddNew("TownLocation")), _master.Furniture.AddNew("Chair"));
        var odd = new SkyrimMod(ModKey.FromFileName(plugin), SkyrimRelease.SkyrimSE);
        var stool = odd.Furniture.AddNew("Stool");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, odd);
        var writer = BuiltPatchers.Open("bos", modlist).Writers.ShouldHaveSingleItem();

        writer.CanExpress(new Edit(placed.FormKey, new SetLink(RecordLink.BaseObject, stool.FormKey)), modlist.Context(placed)).ShouldBe(written);
    }

    [Fact]
    public void AnEditWhoseReferenceIsNotGivenIsReportedNotWritableWhileACarriedLineIsStillWritten()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var stool = _master.Furniture.AddNew("Stool");
        var inn = Cell("InnCell", _master.Locations.AddNew("TownLocation"));
        var kept = Place(inn, chair);
        var lost = Place(inn, chair);
        var carried = Place(inn, chair);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        var writer = BuiltPatchers.Open("bos", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new(kept.FormKey, new SetLink(RecordLink.BaseObject, stool.FormKey)),
            new(lost.FormKey, new SetLink(RecordLink.BaseObject, stool.FormKey)),
            new(carried.FormKey, new FrameworkAction("bos", "Forms", "Chair|Stool")),
        ];
        using var output = new TempTree();

        var result = writer.Write(new WriteRequest(edits, new[] { kept }.ToDictionary(r => r.FormKey, modlist.Context), modlist, new FolderFiles(output.Root), "Out"));

        result.Problems.ShouldBe([new NotWritable(lost.FormKey)]);
        output.Lines("Out_SWAP.ini").ShouldBe(["; Written by PatchStudio", "[Forms]", "Chair|Stool", "[References]", $"0x{kept.FormKey.ID:X}~Skyrim.esm|0x{stool.FormKey.ID:X}~Skyrim.esm"]);
    }

    private static RuleSource Line(int line) => new("A_SWAP.ini", line);

    private static Change[] Moved(Furniture to) =>
    [
        new SetLink(RecordLink.BaseObject, to.FormKey),
        new SetField(RecordField.PositionX, 1),
        new SetField(RecordField.PositionY, 2),
        new SetField(RecordField.PositionZ, 3),
        new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true),
    ];

    private static string Id(PlacedObject record) => $"{record.FormKey.ID:X}~Skyrim.esm";

    private Cell Cell(string editorId, Location location)
    {
        var cell = new Cell(_master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = editorId, Flags = Mutagen.Bethesda.Skyrim.Cell.Flag.IsInteriorCell };
        cell.Location.SetTo(location);
        _master.Cells.Records.Add(new CellBlock
        {
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
        });
        return cell;
    }

    private PlacedObject Place(Cell cell, Furniture furniture)
    {
        var placed = new PlacedObject(_master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(furniture.FormKey) };
        cell.Temporary.Add(placed);
        return placed;
    }
}
