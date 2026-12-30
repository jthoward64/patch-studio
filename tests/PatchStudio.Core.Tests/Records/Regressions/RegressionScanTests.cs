// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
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

        var data = SetArmors.Data(tree, _base, lower, winner);
        var found = RegressionScan.Of(data).ShouldHaveSingleItem();

        (found.Record, found.Kind.RecordType, found.Winner).ShouldBe((hall.FormKey, "Cell", winner.ModKey));
        found.Fields.Select(f => (f.Field.Name, f.Setter)).ShouldBe([("Music", lower.ModKey)]);
        var told = new ProjectSession(data, Project.Of([]), "", []).Modlist.Regressions().ShouldHaveSingleItem().Fields.ShouldHaveSingleItem();
        told.Now.ShouldBeNull();
        told.Restored.ShouldBe(tune.FormKey);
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
    public void AWinnerGoingBackToTheUnofficialPatchsValueIsReportedThoughItIsNotTheMasters()
    {
        using var tree = new TempTree();
        var (hall, tune, fix) = (Interior("Hall"), _base.MusicTypes.AddNew("Tune"), _base.MusicTypes.AddNew("Fix"));
        var patch = Override("Unofficial Skyrim Special Edition Patch.esp", hall, c => c.Music.SetTo(fix));
        var lower = Override("Lower.esp", hall, c => c.Music.SetTo(tune));
        var winner = Override("Winner.esp", hall, c => c.Music.SetTo(fix));

        Reported(SetArmors.Data(tree, _base, patch, lower, winner)).ShouldBe([("Cell", "Music", lower.ModKey)]);
    }

    [Fact]
    public void AFieldWhoseSetterTheWinnerMastersIsFoundButNotReported()
    {
        using var tree = new TempTree();
        var (hall, tune) = (Interior("Hall"), _base.MusicTypes.AddNew("Tune"));
        var lower = Override("Lower.esp", hall, c => c.Music.SetTo(tune));
        var place = lower.Locations.AddNew("Place");
        var other = Override("Other.esp", hall, c =>
        {
            c.Music.SetTo(tune);
            c.Flags |= Cell.Flag.PublicArea;
        });
        // a link into the plugin makes it a master
        var winner = Override("Winner.esp", hall, c => c.Location.SetTo(place));
        var data = SetArmors.Data(tree, _base, lower, winner);

        RegressionScan.Of(data).ShouldHaveSingleItem().Fields.Select(f => (f.Field.Name, f.Reported)).ShouldBe([("Music", false)]);
        Reported(data).ShouldBeEmpty();
        using var both = new TempTree();
        Reported(SetArmors.Data(both, _base, lower, other, winner)).ShouldBe([("Cell", "Music", other.ModKey), ("Cell", "PublicArea", other.ModKey)], ignoreOrder: true);
    }

    [Fact]
    public void ACellsEditorIdPutBackIsFoundButNotReported()
    {
        using var tree = new TempTree();
        var hall = Interior("Hall");
        var data = SetArmors.Data(tree, _base, Override("Lower.esp", hall, c => c.EditorID = "HallRenamed"), Override("Winner.esp", hall, c => c.Name = "Great Hall"));

        RegressionScan.Of(data).ShouldHaveSingleItem().Fields.Select(f => (f.Field.Name, f.Reported)).ShouldBe([("EditorID", false)]);
        Reported(data).ShouldBeEmpty();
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
    public void MaxHeightsALowerPluginRaisesAreARegressionWhenTheWinnerPutsBackTheMastersAndNoneWhenItKeepsThem()
    {
        using var tree = new TempTree();
        var world = _base.Worldspaces.AddNew("World");
        var field = Exterior(world, "Field", c => c.MaxHeightData = Heights(10));
        var lower = Override("Lower.esp", world, field, c => c.MaxHeightData = Heights(20));
        var winner = Override("Winner.esp", world, field, c => c.Name = "Open Field");

        RegressionScan.Of(SetArmors.Data(tree, _base, lower, winner)).ShouldHaveSingleItem().Fields.Select(f => (f.Field.Name, f.Setter)).ShouldBe([("MaxHeightData", lower.ModKey)]);
        using var kept = new TempTree();
        var keeps = Override("Keeps.esp", world, field, c => c.MaxHeightData = Heights(20));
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

    [Fact]
    public void EachGamesTablesNameOnlyFieldsTheirRecordsHaveOnceEach()
    {
        foreach (var release in new[] { GameRelease.SkyrimSE, GameRelease.Fallout4 })
        {
            var kinds = RegressionKind.For(release);
            kinds.Select(k => k.RecordType).ShouldBeUnique();
            kinds.Single(k => k.RecordType == "Npc").Fields.Single(f => f.Field.Name == "Factions").ShouldBeOfType<UnionField>().Tags.ShouldContain("Actors.Factions.Add");
            kinds.Single(k => k.RecordType == "Armor").Fields.Select(f => f.Field.Name).ShouldContain("Keywords");
        }
    }

    [Fact]
    public void AnArmorsNamePutBackIsAWarningOnlyOverANamesTaggedPluginAFactionAPluginGaveAnNpcIsMissingByItsFactionAndAPatchStudioExportIsPassedOver()
    {
        using var tree = new TempTree();
        var armor = _base.Armors.AddNew("Cuirass");
        armor.Name = "Cuirass";
        var (guards, thieves) = (_base.Factions.AddNew("Guards"), _base.Factions.AddNew("Thieves"));
        var npc = _base.Npcs.AddNew("Guard");
        npc.Factions.Add(new RankPlacement { Faction = guards.ToLink(), Rank = 0 });
        var renamed = new SkyrimMod(ModKey.FromFileName("Renamed.esp"), SkyrimRelease.SkyrimSE);
        renamed.Armors.Add(new Armor(armor.FormKey, SkyrimRelease.SkyrimSE) { EditorID = "Cuirass", Name = "Steel Cuirass" });
        var recruited = renamed.Npcs.GetOrAddAsOverride(npc);
        recruited.Factions.Add(new RankPlacement { Faction = thieves.ToLink(), Rank = 2 });
        recruited.Factions[0].Rank = 1;
        var winner = new SkyrimMod(ModKey.FromFileName("Winner.esp"), SkyrimRelease.SkyrimSE);
        winner.Armors.Add(new Armor(armor.FormKey, SkyrimRelease.SkyrimSE) { EditorID = "Cuirass", Name = "Cuirass", Value = 50 });
        winner.Npcs.GetOrAddAsOverride(npc).Factions[0].Rank = 0;

        var found = RegressionScan.Of(SetArmors.Data(tree, _base, renamed, winner));
        found.Select(r => (r.Kind.RecordType, r.Fields.Single().Field.Name, r.Fields.Single().Setter, r.Fields.Single().Tagged))
            .ShouldBe([("Armor", "Name", renamed.ModKey, false), ("Npc", "Factions", renamed.ModKey, false)], ignoreOrder: true);
        var factions = ((INpcGetter)found.Single(r => r.Kind.RecordType == "Npc").Fields.Single().Source).Factions;
        factions.Select(f => (f.Faction.FormKey, f.Rank)).ShouldBe([(guards.FormKey, 0), (thieves.FormKey, 2)]);

        renamed.ModHeader.Description = "{{BASH:Names}}";
        using var other = new TempTree();
        RegressionScan.Of(SetArmors.Data(other, _base, renamed, winner)).Single(r => r.Kind.RecordType == "Armor").Fields.Single().Tagged.ShouldBeTrue();

        winner.ModHeader.Description = ProjectStamp.Description(Guid.NewGuid());
        using var exported = new TempTree();
        RegressionScan.Of(SetArmors.Data(exported, _base, renamed, winner)).ShouldBeEmpty();
    }

    // as health checks are given them
    private static List<(string, string, ModKey)> Reported(GameData data) =>
        [.. new ProjectSession(data, Project.Of([]), "", []).Modlist.Regressions().SelectMany(r => r.Fields.Select(f => (r.RecordType, f.Field, f.Setter)))];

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

    private static CellMaxHeightData Heights(byte peak)
    {
        var heights = new CellMaxHeightData { Offset = 64 };
        heights.HeightMap[5, 7] = peak;
        return heights;
    }

    private static void Place(Worldspace world, Cell cell) =>
        world.SubCells.Add(new WorldspaceBlock { BlockNumberX = 0, BlockNumberY = 0, GroupType = GroupTypeEnum.ExteriorCellBlock, Items = [new WorldspaceSubBlock { BlockNumberX = 0, BlockNumberY = 0, GroupType = GroupTypeEnum.ExteriorCellSubBlock, Items = [cell] }] });

    private static void Place(SkyrimMod mod, Cell cell) =>
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellBlock, SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }] });
}
