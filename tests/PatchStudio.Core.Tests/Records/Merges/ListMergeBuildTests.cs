// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Merges;
using Shouldly;

namespace PatchStudio.Core.Tests.Records.Merges;

public sealed class ListMergeBuildTests
{
    [Fact]
    public void AMergedListsLayerIsSavedAndReadBackAsOne()
    {
        using var tree = new TempTree();
        ProjectFolder.Create(tree.Path("P"), With());

        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single().Merging.ShouldBe(ListMerging.Default);
    }

    [Fact]
    public void AFallout4ListAndContainerAreExportedMergedWithTheListsFieldsAndEachEntrysOwnChance()
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var (a, b, c, d) = (master.MiscItems.AddNew("A"), master.MiscItems.AddNew("B"), master.MiscItems.AddNew("C"), master.MiscItems.AddNew("D"));
        var list = master.LeveledItems.AddNew("Loot");
        list.Entries = [Entry(a), Entry(b)];
        var chest = master.Containers.AddNew("Chest");
        chest.Items = [Item(a)];
        var lower = new Fallout4Mod(ModKey.FromFileName("Lower.esp"), Fallout4Release.Fallout4);
        var lowerList = lower.LeveledItems.GetOrAddAsOverride(list);
        lowerList.Entries = [Entry(a), Entry(b), Entry(c, chance: 40)];
        lowerList.MaxCount = 3;
        lower.Containers.GetOrAddAsOverride(chest).Items = [Item(a), Item(c)];
        var winner = new Fallout4Mod(ModKey.FromFileName("Winner.esp"), Fallout4Release.Fallout4);
        winner.LeveledItems.GetOrAddAsOverride(list).Entries = [Entry(a), Entry(b), Entry(d)];
        winner.Containers.GetOrAddAsOverride(chest).Items = [Item(a), Item(d)];
        tree.Dir("game/Data");
        foreach (var mod in new[] { master, lower, winner })
        {
            mod.WriteToBinary(tree.Path($"game/Data/{mod.ModKey.FileName}"));
        }
        tree.File("plugins.txt", "*Base.esm\n*Lower.esp\n*Winner.esp\n");
        var session = new ProjectSession(GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), With(), tree.Path("project"), []);

        var (step, records) = ListMergeBuild.Run(session, "Merged Lists");
        session.Rerun("m", step);
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();

        records.ShouldBe(2);
        var generator = Generators.Of(step.Run.Generator, session.Patchers);
        (generator.Kind, generator.Reruns, session.StalenessOf("m")).ShouldBe((GeneratorKind.MergedLists, true, Staleness.Fresh));
        using var esp = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var written = esp.LeveledItems.ShouldHaveSingleItem();
        written.Entries!.Select(e => (e.Data!.Reference.FormKey, e.Data.ChanceNone)).ShouldBe([(a.FormKey, Percent.Zero), (b.FormKey, Percent.Zero), (c.FormKey, new Percent(0.4)), (d.FormKey, Percent.Zero)]);
        written.MaxCount.ShouldBe((byte)3);
        esp.Containers.ShouldHaveSingleItem().Items!.Select(i => i.Item.Item.FormKey).ShouldBe([a.FormKey, d.FormKey, c.FormKey]);
    }

    private static LeveledItemEntry Entry(MiscItem item, int chance = 0) =>
        new() { Data = new LeveledItemEntryData { Reference = item.ToLink<IItemGetter>(), Level = 1, Count = 1, ChanceNone = new Percent(chance / 100d) } };

    private static ContainerEntry Item(MiscItem item) => new() { Item = new ContainerItem { Item = item.ToLink<IItemGetter>(), Count = 1 } };

    private static Project With() => new("P", null, [new RulesLayer("m", "Merged Lists", EspWriter.Id) { Merging = ListMerging.Default }], [new LayerItem("m")]);
}
