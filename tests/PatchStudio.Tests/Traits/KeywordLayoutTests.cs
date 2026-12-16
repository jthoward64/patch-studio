// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Vanilla's keyword layout in the Traits panel: selects that warn, and chip lists for long families.</summary>
public sealed class KeywordLayoutTests
{
    [Fact]
    public Task AWeightClassPickedOverThePluginsOwnWarnsOfWhatItReplacesUntilUndone() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var plate = game.Mod("Armory").Armors.AddNew("Plate");
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        using var project = await Selected(game).ConfigureAwait(true);
        var weight = TraitTree.SelectNamed(project.Traits!, "Weight class")!;
        weight.Warning.ShouldBeNull();

        weight.Dropdown.Selected = weight.Dropdown.Options.Single(o => o.Label == "Heavy");
        await Ui.Until(() => project.IsDirty, "the pick to change the project").ConfigureAwait(true);
        await Ui.Until(() => TraitTree.SelectNamed(project.Traits!, "Weight class")?.Warning is not null, "the warning").ConfigureAwait(true);

        TraitTree.SelectNamed(project.Traits!, "Weight class")!.Warning.ShouldBe(Formats.Format(Formats.TraitsReplaces, "Light"));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty && TraitTree.SelectNamed(project.Traits!, "Weight class")?.Warning is null, "the warning to go with the undo").ConfigureAwait(true);
    });

    [Fact]
    public Task AToggleOnASelectsLineAppliesItsKeywordAndLeavesTheSelectAlone() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("VendorItemArmor", "VendorItemClothing", "VendorNoSale");
        var plate = game.Mod("Armory").Armors.AddNew("Plate");
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("VendorItemArmor"))];
        using var project = await Selected(game).ConfigureAwait(true);
        var vendor = TraitTree.SelectNamed(project.Traits!, "Vendor")!;
        vendor.Toggles.Select(r => r.State.Trait.QualifiedName).ShouldBe(["vanilla:VendorNoSale"]);
        vendor.Dropdown.Selected!.Key.ShouldBe("vanilla:VendorItemArmor");

        await vendor.Toggles.Single().Toggle.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => TraitTree.SelectNamed(project.Traits!, "Vendor")!.Toggles.Single().IsChecked == true, "the toggle to show on").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBe([Actions.Applied("vanilla:VendorNoSale", plate.FormKey)], Actions.Comparer);
        TraitTree.SelectNamed(project.Traits!, "Vendor")!.Dropdown.Selected!.Key.ShouldBe("vanilla:VendorItemArmor");
    });

    [Fact]
    public Task AChipListShowsWhatALocationHasAndAddsAndTakesOffOthers() => Headless.Run(async () =>
    {
        string[] types = ["LocTypeCity", "LocTypeTown", "LocTypeDungeon", "LocTypeInn", "LocTypeStore", "LocTypeFarm", "LocTypeMine", "LocTypeCastle", "LocTypeTemple", "LocTypeCave"];
        using var game = new SkyrimMo2(types);
        var town = game.Mod("Places").Locations.AddNew("Riverbend");
        town.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("LocTypeTown")), new FormLink<IKeywordGetter>(game.Keyword("LocTypeInn"))];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project to open").ConfigureAwait(true);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Location");
        await Ui.Until(() => project.Records.Rows.Count == 1, "the location to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records.Rows.Single());
        await Ui.Until(() => List(project) is not null, "the chip list").ConfigureAwait(true);
        Chips(project).ShouldBe(["vanilla:LocTypeTown", "vanilla:LocTypeInn"], ignoreOrder: true);
        List(project)!.Choices.Count.ShouldBe(8);

        List(project)!.Adding = List(project)!.Choices.Single(c => c.Key == "vanilla:LocTypeFarm");
        await Ui.Until(() => Chips(project).Contains("vanilla:LocTypeFarm"), "the added type to become a chip").ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBe([Actions.Applied("vanilla:LocTypeFarm", town.FormKey)], Actions.Comparer);
        List(project)!.Choices.Count.ShouldBe(7);

        await List(project)!.Chips.Single(c => c.State.Trait.QualifiedName == "vanilla:LocTypeFarm").Toggle.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Chips(project).Contains("vanilla:LocTypeFarm"), "the chip to go").ConfigureAwait(true);
        project.Session!.Replay.Edits.ShouldBeEmpty();
    });

    private static async Task<ProjectViewModel> Selected(SkyrimMo2 game)
    {
        var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => project.Traits!.Layouts.Count > 0, "the Traits panel").ConfigureAwait(true);
        return project;
    }

    private static ViewModels.Traits.Layout.TraitListViewModel? List(ProjectViewModel project) => TraitTree.ListNamed(project.Traits!, "Location type");

    private static List<string> Chips(ProjectViewModel project) => [.. List(project)?.Chips.Select(c => c.State.Trait.QualifiedName) ?? []];
}
