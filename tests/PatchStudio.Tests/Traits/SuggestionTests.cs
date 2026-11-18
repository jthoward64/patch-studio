// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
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
        await project.Traits!.AcceptAll.Execute().ToTask().ConfigureAwait(true);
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

    [Fact]
    public Task OneAcceptAllTakesWhatFollowsFromTheSuggestionsToo() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        foreach (var (id, name) in new[] { (0x6BBD2u, "ArmorHeavy"), (0x6C0ECu, "ArmorCuirass"), (0x8F959u, "VendorItemArmor") })
        {
            game.Master.Keywords.Add(new Keyword(new FormKey(game.Master.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = name });
        }
        var orf = game.Plugin(ModKey.FromFileName("Outfit Recognition Framework.esp"));
        orf.Keywords.Add(new Keyword(new FormKey(orf.ModKey, 0x817), SkyrimRelease.SkyrimSE) { EditorID = "ORF_Sturdy" });
        // a heavy cuirass of 40 or more is sturdy, which outfit keywords only sees once vanilla's heavy and cuirass keywords are on it
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        (cuirass.Name, cuirass.ArmorRating) = ("Cuirass", 50);
        cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => Suggested(project).Contains("Sturdy") && !project.Traits!.Working, "the sturdy suggestion", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);
        Row(project, "Heavy").FollowsOn.ShouldBeNull();
        Row(project, "Sturdy").FollowsOn.ShouldBe(Strings.SuggestionFollowsOn);

        await project.Traits!.AcceptAll.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => Suggested(project).Count == 0 && !project.Traits.Working, "nothing left suggested", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);
        project.Session!.Replay.Traits[cuirass.FormKey].Keys.Order().ShouldBe(["outfit:ORF_Sturdy", "vanilla:ArmorCuirass", "vanilla:ArmorHeavy", "vanilla:VendorItemArmor"]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        project.Project.Actions.ShouldBeEmpty();
        project.CanUndo.ShouldBeFalse();
    });

    [Fact]
    public Task AcceptAllLeavesTraitsSuggestedFromOneExclusiveGroupForTheUserToChoose() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Top").Name = "Top";
        var suggests = new FakeRecipe("suggest", _ => ["p:covered", "p:exposed", "p:tag"]);
        var patcher = new FakePatcher("p", [new FakeTrait("covered", _ => [], "chest"), new FakeTrait("exposed", _ => [], "chest"), new FakeTrait("tag", _ => [])], [suggests]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => Suggested(project).Count == 3 && !project.Traits!.Working, "the suggestions").ConfigureAwait(true);
        Row(project, "covered").ClashWarning.ShouldBe(Formats.Format(Formats.SuggestionClash, "exposed"));
        Row(project, "tag").ClashWarning.ShouldBeNull();

        await project.Traits!.AcceptAll.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => Suggested(project).Order().SequenceEqual(["covered", "exposed"]), "the clashing pair left", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);
        await Row(project, "exposed").Accept.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Suggested(project).Count == 0, "the other of the pair to go once one is chosen", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);
    });

    private static List<string> Suggested(ProjectViewModel project) => [.. project.Traits!.Suggestions.SelectMany(g => g.Rows).Select(r => r.DisplayName)];

    private static ViewModels.Traits.SuggestionRowViewModel Row(ProjectViewModel project, string name) =>
        project.Traits!.Suggestions.SelectMany(g => g.Rows).Single(r => r.DisplayName == name);
}
