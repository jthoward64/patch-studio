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
        var project = new Project("P", null, [new RulesLayer("r", "Restored Fields", EspWriter.Id) { Derived = DerivedLayer.RestoredFields }], [new LayerItem("r")]);
        var session = new ProjectSession(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), project, tree.Path("project"), []);

        RegressionScan.Of(session.Records.Data).ShouldHaveSingleItem().Fields.ShouldAllBe(f => f.Tagged);
        var (step, records) = DerivedBuilds.Run(session, DerivedLayer.RestoredFields, "Restored Fields");
        session.Rerun("r", step);
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();

        records.ShouldBe(1);
        var generator = Generators.Of(step.Run.Generator, session.Patchers);
        (generator.Kind, session.StalenessOf("r")).ShouldBe((GeneratorKind.RestoredFields, Staleness.Fresh));
        using var esp = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var written = esp.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem();
        (written.Music.FormKey, written.Flags.HasFlag(Cell.Flag.PublicArea), written.Lighting?.FogNear, written.Name?.String).ShouldBe((tune.FormKey, true, 5f, "Great Hall"));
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
