// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>Narrowing the record list to the records a layer's Edits reach, from the layers panel, following the layer as it changes.</summary>
public sealed class LayerFilterTests
{
    [Fact]
    public Task FilteringToAHandMadeLayerListsItsRecordsOfEveryTypeAndFollowsItsEditsUntilItGoes() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = Armor(armory, "Plate");
        var mail = Armor(armory, "Mail");
        var sword = armory.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        using var project = await Listed(game, TestFilters.New()).ConfigureAwait(true);
        var records = project.Records!;
        var hand = project.Session!.Project.Layers.Single();
        await Rename(project, plate, "Plate").ConfigureAwait(true);
        await Rename(project, sword.FormKey, "Sword").ConfigureAwait(true);

        await project.Layers.FilterRecords.Execute(Row(project, hand.Id)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Names(records) == "Plate,Sword", "the layer's armor and weapon").ConfigureAwait(true);
        records.Kind!.IsAll.ShouldBeTrue();
        var chip = records.Filters.Chips.ShouldHaveSingleItem();
        (chip.Kind, chip.Text).ShouldBe((FilterKinds.Layer, ChipText.Of(Strings.ChipLayer, [hand.Name])));

        await Rename(project, mail, "Mail").ConfigureAwait(true);
        await Ui.Until(() => Names(records) == "Mail,Plate,Sword", "the record edited since").ConfigureAwait(true);

        records.Kind = records.Kinds.Single(k => k.Name == "Armor");
        await Ui.Until(() => Names(records) == "Mail,Plate", "the layer's armors").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Kind.ShouldBe(FilterKinds.Layer);

        await project.Layers.Add.Execute(project.Layers.Targets[0]).ToTask().ConfigureAwait(true);
        await project.Layers.Delete.Execute(Row(project, hand.Id)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => records.Rows.Count == 0, "none once the layer goes").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Kind.ShouldBe(FilterKinds.Layer);
    });

    [Fact]
    public Task ASavedLayerFilterNarrowsToTheLayerAgainAndStillFollowsIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = Armor(armory, "Plate");
        var mail = Armor(armory, "Mail");
        Armor(armory, "Coat");
        using var project = await Listed(game, TestFilters.New()).ConfigureAwait(true);
        var records = project.Records!;
        var hand = project.Session!.Project.Layers.Single();
        await Rename(project, plate, "Plate").ConfigureAwait(true);
        await project.Layers.FilterRecords.Execute(Row(project, hand.Id)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Names(records) == "Plate", "the layer's record").ConfigureAwait(true);

        records.Saved.Name = "Mine";
        await records.Saved.Save.Execute().ToTask().ConfigureAwait(true);
        records.Filters.ClearAll.Execute().Subscribe();
        await Ui.Until(() => records.Rows.Any(r => r.Name == "Coat"), "the record outside the layer again").ConfigureAwait(true);
        await records.Saved.Rows.Single().Apply.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Names(records) == "Plate", "the layer's record again").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Values.Single().Saved.ShouldBeNull();

        await Rename(project, mail, "Mail").ConfigureAwait(true);
        await Ui.Until(() => Names(records) == "Mail,Plate", "the record edited since").ConfigureAwait(true);
    });

    private static FormKey Armor(SkyrimMod mod, string name)
    {
        var armor = mod.Armors.AddNew(name);
        armor.Name = name;
        return armor.FormKey;
    }

    private static Task<Unit> Rename(ProjectViewModel project, FormKey record, string name) =>
        project.Act.Execute([new AddRule(new Edit(record, new SetName(name + " Edited")))]).ToTask();

    private static LayerRow Row(ProjectViewModel project, string layer) =>
        project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.Id == layer);

    private static string Names(RecordListViewModel records) =>
        string.Join(",", records.Rows.Select(r => r.Name.Replace(" Edited", "", StringComparison.Ordinal)).Order(StringComparer.Ordinal));

    private static async Task<ProjectViewModel> Listed(SkyrimMo2 game, SavedFilters store)
    {
        var project = ProjectSetup.Open(game.Write(), filters: store);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count > 0, "the armors listed").ConfigureAwait(true);
        return project;
    }
}
