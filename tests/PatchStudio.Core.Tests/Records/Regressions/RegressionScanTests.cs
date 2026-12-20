// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records.Regressions;
using Shouldly;

namespace PatchStudio.Core.Tests.Records.Regressions;

public sealed class RegressionScanTests
{
    private readonly SkyrimMod _base = new(ModKey.FromFileName("Base.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AWinnerPuttingBackALowerPluginsMusicIsARegressionNamingThatPlugin()
    {
        using var tree = new TempTree();
        var (hall, tune) = (Interior("Hall"), _base.MusicTypes.AddNew("Tune"));
        var lower = Override("Lower.esp", hall, c => c.Music.SetTo(tune));
        var winner = Override("Winner.esp", hall, c => c.Name = "Great Hall");

        var found = RegressionScan.Of(SetArmors.Data(tree, _base, lower, winner)).ShouldHaveSingleItem();

        (found.Record, found.Kind.RecordType, found.Winner).ShouldBe((hall.FormKey, "Cell", winner.ModKey));
        found.Fields.Select(f => (f.Field.Name, f.Setter)).ShouldBe([("Music", lower.ModKey)]);
    }

    [Fact]
    public void AWinnerGivingAThirdValueOrKeepingTheLowerOneIsNoRegression()
    {
        using var tree = new TempTree();
        var (hall, tune, song) = (Interior("Hall"), _base.MusicTypes.AddNew("Tune"), _base.MusicTypes.AddNew("Song"));
        var lower = Override("Lower.esp", hall, c => c.Music.SetTo(tune));
        var third = Override("Third.esp", hall, c => c.Music.SetTo(song));
        var keeps = Override("Keeps.esp", hall, c => c.Music.SetTo(song));

        RegressionScan.Of(SetArmors.Data(tree, _base, lower, third, keeps)).ShouldBeEmpty();
    }

    [Fact]
    public void AValueTheUnofficialPatchSetsIsTheBaseGamesSoAWinnerGoingBackToItOverAnotherIsTheRegression()
    {
        using var tree = new TempTree();
        var (hall, tune, fix) = (Interior("Hall"), _base.MusicTypes.AddNew("Tune"), _base.MusicTypes.AddNew("Fix"));
        var patch = Override("Unofficial Skyrim Special Edition Patch.esp", hall, c => c.Music.SetTo(fix));
        var lower = Override("Lower.esp", hall, c => c.Music.SetTo(tune));
        var winner = Override("Winner.esp", hall, c => c.Music.SetTo(fix));
        var keepsPatch = Override("KeepsPatch.esp", hall, c => c.Music.SetTo(fix));

        RegressionScan.Of(SetArmors.Data(tree, _base, patch, lower, winner)).ShouldHaveSingleItem().Fields.Single().Setter.ShouldBe(lower.ModKey);
        using var other = new TempTree();
        RegressionScan.Of(SetArmors.Data(other, _base, patch, keepsPatch, Override("Also.esp", hall, c => c.Music.SetTo(fix)))).ShouldBeEmpty();
    }

    [Fact]
    public void AFlagTheWinnerClearsIsARegressionAndAnExteriorFieldIsNotCheckedOnAnInterior()
    {
        using var tree = new TempTree();
        var (hall, place) = (Interior("Hall"), _base.Regions.AddNew("Place"));
        var lower = Override("Lower.esp", hall, c =>
        {
            c.Flags |= Cell.Flag.PublicArea;
            c.Regions = [place.ToLink()];
        });
        var winner = Override("Winner.esp", hall, c => c.Name = "Hall");

        RegressionScan.Of(SetArmors.Data(tree, _base, lower, winner)).ShouldHaveSingleItem().Fields.Select(f => f.Field.Name).ShouldBe(["PublicArea"]);
    }

    [Fact]
    public void RegionsAnyNonBasePluginAddsAreMissingWhenTheWinnerLacksThemAndRestoringAddsThemToTheWinnersOwn()
    {
        using var tree = new TempTree();
        var (world, wild, coast, hills, own) = (_base.Worldspaces.AddNew("World"), _base.Regions.AddNew("Wild"), _base.Regions.AddNew("Coast"), _base.Regions.AddNew("Hills"), _base.Regions.AddNew("Own"));
        var field = Exterior(world, "Field", c => c.Regions = [wild.ToLink()]);
        var lower = Override("Lower.esp", world, field, c => c.Regions!.Add(coast.ToLink()));
        var other = Override("Other.esp", world, field, c => c.Regions!.Add(hills.ToLink()));
        var winner = Override("Winner.esp", world, field, c =>
        {
            c.Name = "Open Field";
            c.Regions!.Add(own.ToLink());
        });

        var found = RegressionScan.Of(SetArmors.Data(tree, _base, lower, other, winner)).ShouldHaveSingleItem();

        var setter = found.Fields.ShouldHaveSingleItem();
        (setter.Field.Name, setter.Setter).ShouldBe(("Regions", other.ModKey));
        ((ICellGetter)setter.Source).Regions!.Select(r => r.FormKey).ShouldBe([wild.FormKey, own.FormKey, coast.FormKey, hills.FormKey]);
        using var kept = new TempTree();
        var keeps = Override("Keeps.esp", world, field, c => c.Regions = [wild.ToLink(), coast.ToLink(), own.ToLink()]);
        RegressionScan.Of(SetArmors.Data(kept, _base, lower, keeps)).ShouldBeEmpty();
    }

    [Fact]
    public void OnSkyrimAFieldIsTaggedWhenItsSetterCarriesWryeBashsTagForItsGroupAndAFieldNoTagCoversAlwaysIs()
    {
        using var tree = new TempTree();
        var (hall, tune) = (Interior("Hall"), _base.MusicTypes.AddNew("Tune"));
        var tagged = Override("Tagged.esp", hall, c => c.Music.SetTo(tune));
        tagged.ModHeader.Description = "Hall music {{BASH:C.Music, Names}}";
        var plain = Override("Plain.esp", hall, c =>
        {
            c.Music.SetTo(tune);
            c.Flags |= Cell.Flag.PublicArea;
            c.EditorID = "HallRenamed";
        });
        var winner = Override("Winner.esp", hall, c => c.Name = "Great Hall");

        RegressionScan.Of(SetArmors.Data(tree, _base, tagged, winner)).ShouldHaveSingleItem().Fields.Select(f => (f.Field.Name, f.Tagged)).ShouldBe([("Music", true)]);
        using var other = new TempTree();
        RegressionScan.Of(SetArmors.Data(other, _base, plain, Override("Winner.esp", hall, c => c.Name = "Great Hall"))).ShouldHaveSingleItem().Fields
            .Select(f => (f.Field.Name, f.Tagged)).ShouldBe([("EditorID", true), ("Music", false), ("PublicArea", false)], ignoreOrder: true);
    }

    private Cell Interior(string editorId)
    {
        var cell = new Cell(_base.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = editorId, Flags = Cell.Flag.IsInteriorCell };
        Place(_base, cell);
        return cell;
    }

    private static SkyrimMod Override(string name, Cell cell, Action<Cell> change)
    {
        var mod = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        var copy = cell.DeepCopy();
        change(copy);
        Place(mod, copy);
        return mod;
    }

    private Cell Exterior(Worldspace world, string editorId, Action<Cell> change)
    {
        var cell = new Cell(_base.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = editorId, Grid = new CellGrid() };
        change(cell);
        Place(world, cell);
        return cell;
    }

    private static SkyrimMod Override(string name, Worldspace world, Cell cell, Action<Cell> change)
    {
        var mod = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        var copy = cell.DeepCopy();
        change(copy);
        var shell = new Worldspace(world.FormKey, SkyrimRelease.SkyrimSE) { EditorID = world.EditorID };
        mod.Worldspaces.Add(shell);
        Place(shell, copy);
        return mod;
    }

    private static void Place(Worldspace world, Cell cell) =>
        world.SubCells.Add(new WorldspaceBlock { BlockNumberX = 0, BlockNumberY = 0, GroupType = GroupTypeEnum.ExteriorCellBlock, Items = [new WorldspaceSubBlock { BlockNumberX = 0, BlockNumberY = 0, GroupType = GroupTypeEnum.ExteriorCellSubBlock, Items = [cell] }] });

    private static void Place(SkyrimMod mod, Cell cell) =>
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellBlock, SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }] });
}
