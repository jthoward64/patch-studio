// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class SuggestionTests
{
    [Fact]
    public Task AcceptingDismissingAndAcceptingTheRestEachRecordTheirActionAndLeaveTheList() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorCuirass", "ArmorMaterialIronBanded", "VendorItemArmor");
        var cuirass = game.Mod("Armory").Armors.AddNew("BandedCuirass");
        cuirass.Name = "Iron Banded Cuirass";
        cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => Suggested(project).Order().SequenceEqual(["Armor", "Armor Cuirass", "Heavy", "Iron Banded"]), "vanilla's suggestions", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);

        await Row(project, "Armor Cuirass").Accept.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Suggested(project).Contains("Armor Cuirass"), "the accepted suggestion to leave").ConfigureAwait(true);
        await Row(project, "Armor").Dismiss.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Suggested(project).Contains("Armor"), "the dismissed suggestion to leave").ConfigureAwait(true);
        await project.Traits!.Suggestions.Single().AcceptAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Suggested(project).Count == 0, "the rest to be accepted").ConfigureAwait(true);

        project.Project.Actions.ShouldBe(
        [
            new ApplyTrait("vanilla:ArmorCuirass", [cuirass.FormKey], "vanilla:suggest"),
            new DismissSuggestion("vanilla:suggest", "vanilla:VendorItemArmor", [cuirass.FormKey]),
            new ApplyTrait("vanilla:ArmorHeavy", [cuirass.FormKey], "vanilla:suggest"),
            new ApplyTrait("vanilla:ArmorMaterialIronBanded", [cuirass.FormKey], "vanilla:suggest"),
        ], Actions.Comparer);
        project.Session!.Replay.Traits[cuirass.FormKey].Keys.Order().ShouldBe(["vanilla:ArmorCuirass", "vanilla:ArmorHeavy", "vanilla:ArmorMaterialIronBanded"]);
    });

    [Fact]
    public Task SelectingOtherRecordsStopsWorkingOutSuggestionsForTheLastOnes() => Headless.Run(async () =>
    {
        using var gated = await GatedTraitsTab.Open("First1", "First1", "First2", "First3", "First4", "Second").ConfigureAwait(true);

        gated.Show("First1", "First2", "First3", "First4");
        (await gated.Holding().ConfigureAwait(true)).ShouldBeTrue("the first selection's suggestions to start");
        gated.Show("Second");
        await Ui.Until(() => gated.Asked.Contains("Second"), "the second selection's suggestions to start").ConfigureAwait(true);
        gated.Release();
        await Ui.Until(() => gated.Tab.Traits.Suggestions.SelectMany(g => g.Rows).Any(r => r.Records == Formats.Format(Formats.SuggestionRecords, 1)), "the second selection's suggestion").ConfigureAwait(true);

        await Ui.Until(() => gated.AskedAfter.Contains("Second"), "the second selection's suggestions to finish").ConfigureAwait(true);
        (await gated.Returned().ConfigureAwait(true)).ShouldBeTrue("the held armor's Recipe to return");

        gated.AskedAfter.ShouldNotContain("First1");
    });

    [Fact]
    public Task ATabStartingOnRecordsSuggestsForThemWithoutAnotherSelection() => Headless.Run(async () =>
    {
        using var gated = await GatedTraitsTab.Open("None", ["Kept"], ["Kept"]).ConfigureAwait(true);

        await Ui.Until(() => gated.Tab.Traits.Suggestions.Count > 0 && !gated.Tab.Traits.Working, "the kept armor's suggestions").ConfigureAwait(true);

        gated.Asked.Distinct().ShouldBe(["Kept"]);
    });

    [Fact]
    public Task TheTraitsShowTheyAreWorkingUntilTheSelectionsSuggestionsAreIn() => Headless.Run(async () =>
    {
        using var gated = await GatedTraitsTab.Open("Held", "Held").ConfigureAwait(true);
        gated.Tab.Traits.Working.ShouldBeFalse();

        gated.Show("Held");
        await Ui.Until(() => gated.Tab.Traits.Working, "the Traits to show they are working").ConfigureAwait(true);
        (await gated.Holding().ConfigureAwait(true)).ShouldBeTrue("the suggestions to start");
        await Ui.Until(() => gated.Tab.Traits.Summary is not null, "the Traits to show").ConfigureAwait(true);
        gated.Tab.Traits.Working.ShouldBeTrue();
        gated.Release();
        await Ui.Until(() => !gated.Tab.Traits.Working, "the Traits to finish working").ConfigureAwait(true);

        gated.Tab.Traits.Suggestions.ShouldNotBeEmpty();
    });

    private static List<string> Suggested(ProjectViewModel project) => [.. project.Traits!.Suggestions.SelectMany(g => g.Rows).Select(r => r.DisplayName)];

    private static ViewModels.Traits.SuggestionRowViewModel Row(ProjectViewModel project, string name) =>
        project.Traits!.Suggestions.SelectMany(g => g.Rows).Single(r => r.DisplayName == name);
}
