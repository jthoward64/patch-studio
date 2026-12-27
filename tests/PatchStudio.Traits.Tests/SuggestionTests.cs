// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;
using PatchStudio.ViewModels.Traits.Layout;
using PatchStudio.Views.Traits;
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
        await Ui.Until(() => Suggested(project).Order().SequenceEqual(["Armor", "Armor Cuirass", "Heavy"]), "vanilla's always-on suggestions, not the material its name guesses", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);

        ShownByTrait(project).Select(s => s.DisplayName).Order().ShouldBe(["Armor", "Armor Cuirass", "Heavy"]);
        await Row(project, "Armor Cuirass").Accept.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Suggested(project).Contains("Armor Cuirass"), "the accepted suggestion to leave").ConfigureAwait(true);
        await Row(project, "Armor").Dismiss.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Suggested(project).Contains("Armor"), "the dismissed suggestion to leave").ConfigureAwait(true);
        await project.Traits!.AcceptAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Suggested(project).Count == 0, "the rest to be accepted").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBe(
        [
            Actions.Applied("vanilla:ArmorCuirass", cuirass.FormKey, "vanilla:suggest"),
            Actions.Applied("vanilla:ArmorHeavy", cuirass.FormKey, "vanilla:suggest"),
        ], Actions.Comparer);
        project.Project.Dismissals[cuirass.FormKey].ShouldBe(["vanilla:VendorItemArmor"]);
        project.Session!.Replay.Traits[cuirass.FormKey].Keys.Order().ShouldBe(["vanilla:ArmorCuirass", "vanilla:ArmorHeavy"]);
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
        await Ui.Until(() => gated.Tab.Traits.Suggested.Values.Any(s => s.Tip.Contains(Formats.Format(Formats.SuggestionRecords, 1), StringComparison.Ordinal)), "the second selection's suggestion").ConfigureAwait(true);

        await Ui.Until(() => gated.AskedAfter.Contains("Second"), "the second selection's suggestions to finish").ConfigureAwait(true);
        (await gated.Returned().ConfigureAwait(true)).ShouldBeTrue("the held armor's Recipe to return");

        gated.AskedAfter.ShouldNotContain("First1");
    });

    [Fact]
    public Task ATabStartingOnRecordsSuggestsForThemWithoutAnotherSelection() => Headless.Run(async () =>
    {
        using var gated = await GatedTraitsTab.Open("None", ["Kept"], ["Kept"]).ConfigureAwait(true);

        await Ui.Until(() => gated.Tab.Traits.Suggested.Count > 0 && !gated.Tab.Traits.Working, "the kept armor's suggestions").ConfigureAwait(true);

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

        gated.Tab.Traits.Suggested.ShouldNotBeEmpty();
    });

    [Fact]
    public Task OneAcceptAllTakesWhatFollowsFromTheSuggestionsToo() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirass = SturdyCuirasses.Add(game, "Cuirass").Single();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => Suggested(project).Contains("Sturdy") && !project.Traits!.Working, "the sturdy suggestion", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);
        Row(project, "Heavy").Tip.ShouldNotContain(Strings.SuggestionFollowsOn);
        Row(project, "Sturdy").Tip.ShouldContain(Strings.SuggestionFollowsOn);

        await project.Traits!.AcceptAll.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => Suggested(project).Count == 0 && !project.Traits.Working, "nothing left suggested", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);
        project.Session!.Replay.Traits[cuirass].Keys.Order().ShouldBe(SturdyCuirasses.Accepted);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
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

    [Fact]
    public Task ACheckRowsMarkAcceptsItsSuggestionAndMarksClearForAnotherSelection() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Top").Name = "Top";
        armory.Armors.AddNew("Plain").Name = "Plain";
        var patcher = new FakePatcher("p", [new FakeTrait("tag", _ => []), new FakeTrait("other", _ => [])], [new FakeRecipe("suggest", r => r.Name == "Top" ? ["p:tag"] : [])]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var top = project.Records!.Rows.Single(r => r.Name == "Top");
        ProjectSetup.Select(project, top);
        await Ui.Until(() => ShownByTrait(project).Count == 1 && !project.Traits!.Working, "the tag marked on its row").ConfigureAwait(true);
        var row = project.Traits!.Layouts.Select(l => l.Root).OfType<TraitNodeViewModel>().SelectMany(Rows).Single(r => r.Suggestion is not null);
        row.DisplayName.ShouldBe("tag");

        ProjectSetup.Select(project, project.Records.Rows.Single(r => r.Name == "Plain"));
        await Ui.Until(() => ShownByTrait(project).Count == 0 && !project.Traits.Working, "no marks for the plain armor").ConfigureAwait(true);
        ProjectSetup.Select(project, top);
        await Ui.Until(() => row.Suggestion is not null && !project.Traits.Working, "the tag marked again").ConfigureAwait(true);
        await row.Suggestion!.Accept.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => row.Suggestion is null, "the mark to go once accepted").ConfigureAwait(true);
        project.Session!.Replay.Traits[top.Record.FormKey].ShouldBe(new Dictionary<string, string?> { ["p:tag"] = "p:suggest" });
    });

    [Fact]
    public Task AcceptAllTakesWhatDoesNotClashOnSomeRecordsThoughEveryTraitClashesOnAnother() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Top").Name = "Top";
        armory.Armors.AddNew("Plain").Name = "Plain";
        var suggests = new FakeRecipe("suggest", r => r.Name == "Top" ? ["p:covered", "p:exposed"] : ["p:covered"]);
        var patcher = new FakePatcher("p", [new FakeTrait("covered", _ => [], "chest"), new FakeTrait("exposed", _ => [], "chest")], [suggests]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);
        await Ui.Until(() => Suggested(project).SequenceEqual(["covered"]) && !project.Traits!.Working, "the suggestion both share", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);
        Row(project, "covered").ClashWarning.ShouldNotBeNull();

        await project.Traits!.AcceptAll.Execute().ToTask().ConfigureAwait(true);

        var plain = project.Records.Rows.Single(r => r.Name == "Plain").Record.FormKey;
        await Ui.Until(() => project.Session!.Replay.Traits.ContainsKey(plain), "covered accepted for the plain armor").ConfigureAwait(true);
        project.Session!.Replay.Traits.Keys.ShouldBe([plain]);
    });

    [Fact]
    public Task RecordsSelectedTogetherShowOnlyWhatEachIsSuggestedOrAlreadyHas() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Top").Name = "Top";
        armory.Armors.AddNew("Plain").Name = "Plain";
        var suggests = new FakeRecipe("suggest", r => r.Name == "Top" ? ["p:held", "p:marked", "p:shared", "p:only"] : ["p:marked", "p:shared"]);
        var patcher = new FakePatcher("p",
            [new FakeTrait("held", _ => [], present: r => r.Name == "Plain"), new FakeTrait("marked", _ => []), new FakeTrait("shared", _ => []), new FakeTrait("only", _ => [])],
            [suggests]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var plain = project.Records!.Rows.Single(r => r.Name == "Plain");
        ProjectSetup.Select(project, plain);
        await Ui.Until(() => Suggested(project).Contains("marked") && !project.Traits!.Working, "the plain armor's suggestions").ConfigureAwait(true);
        await Row(project, "marked").Accept.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Traits.ContainsKey(plain.Record.FormKey), "marked applied to the plain armor").ConfigureAwait(true);

        ProjectSetup.Select(project, [.. project.Records.Rows]);

        await Ui.Until(() => Suggested(project).Order().SequenceEqual(["held", "marked", "shared"]) && !project.Traits!.Working, "only what both agree on", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);
        ShownByTrait(project).Select(s => s.DisplayName).Order().ShouldBe(["held", "marked", "shared"]);
        Row(project, "held").Tip.ShouldContain(Formats.Format(Formats.SuggestionRecords, 1));
        Row(project, "shared").Tip.ShouldContain(Formats.Format(Formats.SuggestionRecords, 2));
    });

    [Fact]
    public Task SuggestionsForAnotherSelectionWaitForItsTraitsRatherThanMarkTheRowsShown() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Top").Name = "Top";
        armory.Armors.AddNew("Plain").Name = "Plain";
        var patcher = new FakePatcher("p", [new FakeTrait("tag", _ => []), new FakeTrait("other", _ => [])], [new FakeRecipe("suggest", r => r.Name == "Top" ? ["p:tag"] : [])]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Name == "Top"));
        await Ui.Until(() => ShownByTrait(project).Count == 1 && !project.Traits!.Working, "the tag marked").ConfigureAwait(true);
        var plain = project.Records.Rows.Single(r => r.Name == "Plain").Record.FormKey;
        var patchers = project.Session!.Patchers;

        project.Traits!.ShowSuggestions([plain], [new SuggestionState(patchers.FindRecipe("p:suggest")!, patchers.FindTrait("p:other")!, [plain], "why")]);

        ShownByTrait(project).Select(s => s.DisplayName).ShouldBe(["tag"]);
        project.Traits.Suggested.Keys.ShouldBe(["p:tag"]);
    });

    [Fact]
    public Task AcceptAllSaysWhatItTakesAndWhileSearchingTakesOnlyTheSuggestionsShown() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        var patcher = new FakePatcher("p", [new FakeTrait("tag", _ => []), new FakeTrait("other", _ => []), new FakeTrait("plain", _ => [])], [new FakeRecipe("suggest", _ => ["p:tag", "p:other"])]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var traits = project.Traits!;
        await Ui.Until(() => traits.Suggested.Count == 2 && !traits.Working, "the suggestions").ConfigureAwait(true);
        traits.AcceptAllText.ShouldBe(Formats.Format(Formats.SuggestionAcceptAll, 2));
        traits.AcceptAllTip.ShouldNotBeNull().Split('\n').Skip(1).Order().ShouldBe(["other", "tag"]);
        var window = new Window { Width = 600, Height = 700, Content = new TraitsView { DataContext = traits } };
        window.Show();
        var button = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "AcceptAll");
        button.IsEffectivelyVisible.ShouldBeTrue();

        traits.Search = "plain";
        await Ui.Until(() => traits.Searching, "the Trait without a suggestion alone").ConfigureAwait(true);
        traits.Acceptable.ShouldBeEmpty();
        button.IsVisible.ShouldBeFalse();
        button.IsEffectivelyEnabled.ShouldBeFalse();

        traits.Search = "tag";
        await Ui.Until(() => traits.Acceptable.Count == 1, "the one suggestion shown").ConfigureAwait(true);
        traits.AcceptAllText.ShouldBe(Formats.Format(Formats.SuggestionAcceptAll, 1));
        await Ui.Until(() => window.GetVisualDescendants().OfType<Border>().Any(b => b.Classes.Contains("suggested") && b.IsEffectivelyVisible), "the match marked as suggested").ConfigureAwait(true);
        await traits.AcceptAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => traits.Suggested.Count == 1 && !traits.Working, "the accepted suggestion to leave").ConfigureAwait(true);

        project.Session!.Replay.Traits.Values.Single().Keys.ShouldBe(["p:tag"]);
        window.Close();
    });

    [Fact]
    public Task SearchingAFieldsNameShowsTheFieldSetByHand() => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        using var project = await ArmoryProject.Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, ArmoryProject.Row(project, "Plate Cuirass"));
        var weight = ArmoryProject.Weight(project.Traits!);
        await Ui.Until(() => weight.Text == "30", "the armor's weight").ConfigureAwait(true);
        var window = new Window { Width = 600, Height = 700, Content = new TraitsView { DataContext = project.Traits } };
        window.Show();

        project.Traits!.Search = Strings.EditWeight;
        await Ui.Until(() => project.Traits.Fields.Contains(weight), "the search to find the weight").ConfigureAwait(true);

        await Ui.Until(() => window.GetVisualDescendants().OfType<TextBox>().Any(b => b.DataContext == weight && b.IsEffectivelyVisible && b.Text == "30"), "its field shown").ConfigureAwait(true);
        project.Traits.Fields.ShouldNotContain(project.Traits.Record.Name);
        window.Close();
    });

    private static IEnumerable<TraitRowViewModel> Rows(TraitNodeViewModel node) => node switch
    {
        TraitSectionViewModel section => section.Children.SelectMany(Rows),
        TraitChecksViewModel checks => checks.Rows,
        _ => [],
    };

    private static List<string> Suggested(ProjectViewModel project) => [.. project.Traits!.Suggested.Values.Select(r => r.DisplayName)];

    private static SuggestionViewModel Row(ProjectViewModel project, string name) => project.Traits!.Suggested.Values.Single(r => r.DisplayName == name);

    // every suggestion the panel shows by a Trait: on a check or radio row, or on a line under a select or list
    private static List<SuggestionViewModel> ShownByTrait(ProjectViewModel project) =>
        [.. project.Traits!.Layouts.Select(l => l.Root).OfType<TraitNodeViewModel>().SelectMany(Shown).Distinct()];

    private static IEnumerable<SuggestionViewModel> Shown(TraitNodeViewModel node) => node switch
    {
        TraitSectionViewModel section => section.Children.SelectMany(Shown),
        TraitChecksViewModel checks => checks.Rows.Select(r => r.Suggestion).OfType<SuggestionViewModel>(),
        TraitSelectViewModel select => [.. select.Suggested.Suggestions, .. select.Refinement is { } refinement ? Shown(refinement) : []],
        TraitListViewModel list => list.Suggested.Suggestions,
        TraitChoiceViewModel choice => choice.Content is { } content ? Shown(content) : [],
        _ => [],
    };
}
