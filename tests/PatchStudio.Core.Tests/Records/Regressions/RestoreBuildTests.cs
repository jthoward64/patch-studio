// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Regressions;
using Shouldly;

namespace PatchStudio.Core.Tests.Records.Regressions;

public sealed class RestoreBuildTests
{
    [Fact]
    public void AFallout4CellIsExportedWithTheFieldsAndFlagTheWinnerPutBackAndTheWinnersOwnChangeKept()
    {
        using var tree = new TempTree();
        var (session, hall, tune) = Open(tree, FieldPicks.Default);

        RegressionScan.Of(session.Records.Data).ShouldHaveSingleItem().Fields.ShouldAllBe(f => f.Tagged);
        var (step, records) = DerivedBuilds.Run(session, session.Project.Layers[0]);
        session.Rerun("r", step);
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();

        records.ShouldBe(1);
        var generator = Generators.Of(step.Run.Generator, session.Patchers);
        (generator.Kind, session.StalenessOf("r")).ShouldBe((GeneratorKind.RestoredFields, Staleness.Fresh));
        using var esp = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var written = esp.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem();
        (written.FormKey, written.Music.FormKey, written.Flags.HasFlag(Cell.Flag.PublicArea), written.Lighting?.FogNear, written.Name?.String)
            .ShouldBe((hall, tune, true, 5f, "Great Hall"));
    }

    [Fact]
    public void AFieldTheLayerLeavesOutIsNotGivenBackAndTheCandidatesShowTheWinnersValueBesideTheRestoredOne()
    {
        using var tree = new TempTree();
        var (session, hall, tune) = Open(tree, FieldPicks.Default);
        var candidates = RestoreCandidate.Of(session.Records.Data);
        candidates.Select(c => (c.Pick.Field, c.EditorId, c.Winner.FileName.String, c.Setter.FileName.String, c.Tagged)).ShouldBe(
            [("Lighting", "Hall", "Winner.esp", "Lower.esp", true), ("Music", "Hall", "Winner.esp", "Lower.esp", true), ("PublicArea", "Hall", "Winner.esp", "Lower.esp", true)], ignoreOrder: true);
        var music = candidates.Single(c => c.Pick.Field == "Music");
        (music.Pick.Record, music.Now, music.Restored).ShouldBe((hall, null, tune));
        var flag = candidates.Single(c => c.Pick.Field == "PublicArea");
        (flag.Now, flag.Restored).ShouldBe((false, true));

        var picks = FieldPicks.Default.With(music.Pick, tagged: true, picked: false);
        var (step, records) = DerivedBuilds.Run(session, session.Project.Layers[0] with { Settings = new DerivedSettings(DerivedLayer.RestoredFields) { Picks = picks } });
        session.Rerun("r", step);
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();
        using var esp = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var written = esp.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem();
        (records, written.Music.IsNull, written.Flags.HasFlag(Cell.Flag.PublicArea)).ShouldBe((1, true, true));
        var none = candidates.Aggregate(FieldPicks.Default, (p, c) => p.With(c.Pick, c.Tagged, picked: false));
        DerivedBuilds.Run(session, session.Project.Layers[0] with { Settings = new DerivedSettings(DerivedLayer.RestoredFields) { Picks = none } }).Records.ShouldBe(0);
    }

    private static (ProjectSession Session, FormKey Hall, FormKey Tune) Open(TempTree tree, FieldPicks picks)
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var tune = master.MusicTypes.AddNew("Tune");
        var hall = new Cell(master.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell };
        Place(master, hall);
        var lower = Override("Lower.esp", hall, c =>
        {
            c.Music.SetTo(tune);
            c.Flags |= Cell.Flag.PublicArea;
            c.Lighting = new CellLighting { FogNear = 5 };
        });
        var winner = Override("Winner.esp", hall, c => c.Name = "Great Hall");
        tree.Dir("game/Data");
        foreach (var mod in new[] { master, lower, winner })
        {
            mod.WriteToBinary(tree.Path($"game/Data/{mod.ModKey.FileName}"));
        }
        tree.File("plugins.txt", "*Base.esm\n*Lower.esp\n*Winner.esp\n");
        var project = new Project("P", null, [new RulesLayer("r", "Restored Fields", EspWriter.Id) { Settings = new DerivedSettings(DerivedLayer.RestoredFields) { Picks = picks } }], [new LayerItem("r")]);
        return (new ProjectSession(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), project, tree.Path("project"), []), hall.FormKey, tune.FormKey);
    }

    private static Fallout4Mod Override(string name, Cell cell, Action<Cell> change)
    {
        var mod = new Fallout4Mod(ModKey.FromFileName(name), Fallout4Release.Fallout4);
        var copy = cell.DeepCopy();
        change(copy);
        Place(mod, copy);
        return mod;
    }

    private static void Place(Fallout4Mod mod, Cell cell) =>
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellBlock, SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }] });
}
