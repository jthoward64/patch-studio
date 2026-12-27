// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Running a Recipe type on the records acted on from the record list, through the Run Recipes dialog.</summary>
public sealed class RunRecipesTests
{
    [Fact]
    public Task RunsOnlyThePickedTypesRecipesAndReplacesWhatTheRecordsHadInAGroupSetToReplaceAsOneStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            var run = context.Input;
            run.Selected = run.Types.Single(t => t.Id == "p:guess");
            run.Selected.Groups.Select(g => g.Group).ShouldBe(["G"]);
            run.Selected.Groups.Single().Selected = TraitGroupChoiceViewModel.Options.Single(o => o.Choice == GroupChoice.Replace);
            context.SetOutput(true);
        });

        await project.Records!.RunRecipes.Execute(null).ToTask().ConfigureAwait(true);

        await Ui.Until(
            () => project.Session!.Replay.Traits.GetValueOrDefault(fixture.Armor)?.ContainsKey("p:fresh") == true, "the run's Trait",
            () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        project.Session!.Replay.Traits[fixture.Armor].Keys.ShouldBe(["p:fresh"]);
        project.Project.Actions(TestOrder.Plain).OfType<AddRule>().SelectMany(a => a.Rule.Changes).ShouldContain(new RemoveKeyword(new KeywordForm(fixture.Old)));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });

    [Fact]
    public Task OpensOnApplySuggestionsAndEachTypesDefaultsEachTimeAndCancellingRunsNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        List<RunRecipesViewModel> shown = [];
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            shown.Add(context.Input);
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "p:guess");
            context.SetOutput(false);
        });

        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await project.RunRecipesFor.Execute([.. project.Records.Rows]).ToTask().ConfigureAwait(true);

        shown.Count.ShouldBe(2);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        fixture.Asked.ShouldBe(0);
        var second = new RunRecipesViewModel(project.Session!.Patchers, new Dictionary<string, int> { ["Armor"] = 1 });
        second.Types.Select(t => (t.Id, t.Name)).ShouldBe(
            [
                (RecipeRunType.SuggestionsId, Strings.ApplySuggestionsName), ("host:mesh-siblings", Strings.MeshSiblingsType), ("p:guess", "Guesses"), ("r:marks", "Marks"),
                ("q:weapons", "Weapons"),
            ]);
        second.Selected.ShouldBe(second.Types[0]);
        var suggestions = second.Types[0];
        suggestions.Picks.Select(p => (p.Name, p.IsChecked)).ShouldBe([("p", true), ("q", true), ("r", true), (Strings.MeshSiblingsPatcher, true)]);
        suggestions.Settings.ShouldBeEmpty();
        suggestions.Groups.Select(g => (g.Group, g.Selected.Choice)).ShouldBe([("G", GroupChoice.Merge), ("H", GroupChoice.Merge), ("M", GroupChoice.Merge)]);
        suggestions.ShowsSex.ShouldBeFalse();
        var ask = second.Ask(project.Session.Patchers);
        (ask.Running, ask.Unfollowed.Count, ask.Skipped.Count, ask.Replaced.Count, ask.Recipes.Count).ShouldBe((false, 0, 0, 0, 5));
        var guess = second.Types.Single(t => t.Id == "p:guess");
        guess.ShowsPicks.ShouldBeFalse();
        guess.Groups.Select(g => (g.Group, g.Selected.Choice)).ShouldBe([("G", GroupChoice.Skip)]);
        second.Selected = guess;
        ask = second.Ask(project.Session.Patchers);
        (ask.Running, ask.Unfollowed.Count, ask.Skipped.Count, ask.Replaced.Count).ShouldBe((true, 0, 1, 0));
        ask.Recipes.Select(r => r.QualifiedName).ShouldBe(["p:guess"]);
    });

    [Fact]
    public Task ATypeForOtherRecordTypesIsShownForNoneOfThemAndCannotBePicked() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var run = new RunRecipesViewModel(project.Session!.Patchers, new Dictionary<string, int> { ["Armor"] = 3 });
        var weapons = run.Types.Single(t => t.Id == "q:weapons");

        (weapons.IsEnabled, weapons.CanRun, weapons.Applies).ShouldBe((false, false, Formats.Format(Formats.RunRecipesApplies, 0, 3)));
        run.Types.Single(t => t.Id == "p:guess").Applies.ShouldBe(Formats.Format(Formats.RunRecipesApplies, 3, 3));
        run.Selected = weapons;
        run.Selected.ShouldBe(run.Types[0]);
    });

    [Fact]
    public Task WhatIsPickedForATypesSettingReachesItsRecipes() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = true;
            context.SetOutput(true);
        });

        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);

        await Ui.Until(() => project.Session!.Replay.Traits.ContainsKey(fixture.Armor), "the marked armor").ConfigureAwait(true);
        project.Session!.Replay.Traits[fixture.Armor].Keys.ShouldBe(["r:marked"]);
    });

    [Fact]
    public Task ApplyingSuggestionsLeavesARunOnlyRecipeOut() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        using var accepting = ProjectSetup.AcceptingSuggestions(project);

        await project.Records!.RunRecipes.Execute(null).ToTask().ConfigureAwait(true);

        await Ui.Until(() => project.Session!.Replay.Traits.ContainsKey(fixture.Armor), "the accepted suggestion").ConfigureAwait(true);
        project.Session!.Replay.Traits[fixture.Armor].Keys.ShouldBe(["q:extra"]);
        fixture.Asked.ShouldBe(0);
    });

    [Fact]
    public Task ARunGoesIntoANewGeneratedLayerAboveTheActiveOneKeepingItsSettingsAndHandEditsBelowAndUndoTakesTheLayerAway() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        await project.Act.Execute([new AddRule(new Edit(fixture.Armor, new SetName("Hand")))]).ToTask().ConfigureAwait(true);
        var hand = session.ActiveLayer;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Targets.Select(t => t.Target).ShouldBe([EspWriter.Id]);
            context.Input.Target.Target.ShouldBe(EspWriter.Id);
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = true;
            context.SetOutput(true);
        });

        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);

        await Ui.Until(() => session.Project.Layers.Count == 2, "the run's layer").ConfigureAwait(true);
        var made = session.Active.ShouldNotBeNull();
        (made.Name, made.Target, made.Run.ShouldNotBeNull().Generator, made.Run.Settings["mark"]).ShouldBe(("Marks", EspWriter.Id, "r:marks", "true"));
        made.Run.Version.ShouldBe($"r@{fixture.Marks.Manifest.Version}");
        var stack = StackOrder.Layers(session.Project.Stack).Select(l => l.Layer).ToList();
        stack.IndexOf(made.Id).ShouldBe(stack.IndexOf(hand!) + 1);
        session.Project.Layers.Single(l => l.Id == hand).Rules.ShouldHaveSingleItem().Changes.ShouldBe([new SetName("Hand")]);
        session.Replay.Traits[fixture.Armor].Keys.ShouldBe(["r:marked"]);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        session.Project.Layers.ShouldHaveSingleItem().Id.ShouldBe(hand);
        session.Replay.Traits.ContainsKey(fixture.Armor).ShouldBeFalse();
    });

    [Fact]
    public Task RunningARunsLayerAgainOpensTheDialogOnWhatItWasRunWithAndReplacesItsContentInPlace() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var on = true;
        RunRecipesViewModel? reopened = null;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            if (on)
            {
                context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
                context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = true;
            }
            else
            {
                reopened = context.Input;
                context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = false;
            }
            context.SetOutput(true);
        });
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Replay.Traits.ContainsKey(fixture.Armor), "the run's Trait").ConfigureAwait(true);
        var made = session.Active!;
        await Ui.Until(() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Any(r => r.Id == made.Id && r.CanBuild), "the run's row").ConfigureAwait(true);
        var row = project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.Id == made.Id);
        on = false;

        await project.Layers.Build.Execute(row).ToTask().ConfigureAwait(true);

        reopened.ShouldNotBeNull().Selected.Id.ShouldBe("r:marks");
        reopened.Targets.Single().Target.ShouldBe(made.Target);
        await Ui.Until(() => !session.Replay.Traits.ContainsKey(fixture.Armor), "the Trait gone").ConfigureAwait(true);
        var again = session.Project.Layers.Single(l => l.Id == made.Id);
        (again.Rules.Count, again.Run!.Settings["mark"], session.Project.Layers.Count).ShouldBe((0, "false", 2));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        session.Replay.Traits[fixture.Armor].Keys.ShouldBe(["r:marked"]);
    });

    [Fact]
    public Task RunningALayerAgainSaysWhatItGainedLostAndChangedAndPutsBackTheOldContentUnlessKept() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var on = true;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = on;
            context.SetOutput(true);
        });
        List<Confirmation> keeps = [];
        var keep = false;
        using var kept = project.AskRerunKeep.RegisterHandler(context =>
        {
            keeps.Add(context.Input);
            context.SetOutput(keep);
        });
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Replay.Traits.ContainsKey(fixture.Armor), "the run's Trait").ConfigureAwait(true);
        var made = session.Active!;
        await Ui.Until(() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Any(r => r.Id == made.Id && r.CanBuild), "the run's row").ConfigureAwait(true);
        var row = project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.Id == made.Id);
        var before = session.Project;

        await project.Layers.Build.Execute(row).ToTask().ConfigureAwait(true);

        keeps.ShouldBeEmpty();
        on = false;
        await project.Layers.Build.Execute(row).ToTask().ConfigureAwait(true);

        keeps.ShouldHaveSingleItem().Text.ShouldBe(Formats.Format(Formats.RerunKeepIntro, made.Name, 0, 1, 0));
        session.Replay.Traits[fixture.Armor].Keys.ShouldBe(["r:marked"]);
        session.Project.Layers.Single(l => l.Id == made.Id).Run!.Settings["mark"].ShouldBe("true");

        keep = true;
        await project.Layers.Build.Execute(row).ToTask().ConfigureAwait(true);

        keeps.Count.ShouldBe(2);
        session.Replay.Traits.ContainsKey(fixture.Armor).ShouldBeFalse();
        session.Project.SameAs(before).ShouldBeFalse();
    });

    [Fact]
    public Task CancellingARerunAfterAnotherStepWasDoneTakesBackNeitherTheRerunNorThatStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var on = true;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = on;
            context.SetOutput(true);
        });
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Replay.Traits.ContainsKey(fixture.Armor), "the run's Trait").ConfigureAwait(true);
        var made = session.Active!;
        await Ui.Until(() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Any(r => r.Id == made.Id && r.CanBuild), "the run's row").ConfigureAwait(true);
        var row = project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.Id == made.Id);
        var flagged = new SetFlag(FlagKind.Flagged, [fixture.Armor]);
        using var kept = project.AskRerunKeep.RegisterHandler(context =>
        {
            session.Do([flagged]);
            context.SetOutput(false);
        });
        on = false;

        await project.Layers.Build.Execute(row).ToTask().ConfigureAwait(true);

        session.Project.Flags[fixture.Armor].ShouldBe(FlagKind.Flagged);
        session.Replay.Traits.ContainsKey(fixture.Armor).ShouldBeFalse();
    });

    [Fact]
    public Task RunningALayerAgainOffersOnlyItsOwnTypeAndIsRefusedWhenThatTypeIsGone() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var opened = new List<RunRecipesViewModel>();
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            opened.Add(context.Input);
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = true;
            context.SetOutput(true);
        });
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Replay.Traits.ContainsKey(fixture.Armor), "the run's Trait").ConfigureAwait(true);
        var made = session.Active!;
        await Ui.Until(() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Any(r => r.Id == made.Id && r.CanBuild), "the run's row").ConfigureAwait(true);
        var row = project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.Id == made.Id);

        await project.Layers.Build.Execute(row).ToTask().ConfigureAwait(true);

        opened.Count.ShouldBe(2);
        opened[1].Types.Select(t => t.Id).ShouldBe(["r:marks"]);
        session.Edit(p => p with { Layers = [.. p.Layers.Select(l => l.Id == made.Id ? l with { Run = l.Run! with { Generator = "r:gone" } } : l)] });
        var before = session.Project;

        await project.Layers.Build.Execute(row).ToTask().ConfigureAwait(true);

        opened.Count.ShouldBe(2);
        session.Project.SameAs(before).ShouldBeTrue();
        project.Problems.ShouldBe([Formats.Format(Formats.RerunGeneratorGone, made.Name)]);
    });

    [Fact]
    public Task RunningALayerAgainWithTheSameSettingsKeepsWhatItApplied() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = true;
            context.SetOutput(true);
        });
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Replay.Traits.ContainsKey(fixture.Armor), "the run's Trait").ConfigureAwait(true);
        var made = session.Active!;
        await Ui.Until(() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Any(r => r.Id == made.Id && r.CanBuild), "the run's row").ConfigureAwait(true);
        var row = project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.Id == made.Id);
        var ran = session.Project.Layers.Single(l => l.Id == made.Id).Run!.Ran;

        await project.Layers.Build.Execute(row).ToTask().ConfigureAwait(true);

        await Ui.Until(() => session.Project.Layers.Single(l => l.Id == made.Id).Run!.Ran != ran, "the layer run again").ConfigureAwait(true);
        session.Replay.Traits[fixture.Armor].Keys.ShouldBe(["r:marked"]);
    });

    [Fact]
    public Task ARunsLayerSaysWhenItRanAndWhatItHoldsGoesStaleWhenALayerBelowChangesWhatItReadAndSelectsItsRecords() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var hand = session.ActiveLayer!;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = true;
            context.SetOutput(true);
        });
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Project.Layers.Count == 2, "the run's layer").ConfigureAwait(true);
        var made = session.Active!;
        LayerRow? Shown() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.Id == made.Id);
        LayerRow Row() => Shown()!;
        await Ui.Until(() => Shown()?.Detail is not null, "the run's row").ConfigureAwait(true);

        Row().Detail.ShouldBe(Formats.Format(Formats.LayersRunDetail, made.Run!.Ran.LocalDateTime, 1, 1));
        Row().Made.ShouldBe(Formats.Format(Formats.LayersRunFrom, "r:marks", made.Run.Version));
        Row().IsStale.ShouldBeFalse();
        // out of view, staleness is left until the panel shows
        await Ui.Until(() => project.Layers.StaleFound != Task.CompletedTask, "the staleness worked out in view").ConfigureAwait(true);
        project.Layers.IsShown = false;
        var inView = project.Layers.StaleFound;
        session.Activate(hand);
        await project.Act.Execute([new AddRule(new Edit(fixture.Armor, new SetName("Changed")))]).ToTask().ConfigureAwait(true);
        project.Layers.Refresh();
        await Ui.Until(() => project.Layers.StaleFound != inView, "the staleness asked for").ConfigureAwait(true);
        await project.Layers.StaleFound.ConfigureAwait(true);
        Row().IsStale.ShouldBeFalse();
        project.Layers.IsShown = true;
        await Ui.Until(() => Row().IsStale, "the run's layer stale").ConfigureAwait(true);
        Row().Stale.ShouldBe(Strings.StaleRecords);

        await project.Layers.SelectRecords.Execute(Row()).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Records.SelectedRows.Count == 1, "the run's record selected").ConfigureAwait(true);
        (project.Records.Kind!.IsAll, project.Records.SelectedRows.Single().Record.FormKey).ShouldBe((true, fixture.Armor));
    });

    [Fact]
    public Task RunningStaleLayersAgainRunsEachLowestFirstAndStopsAtOneTheUserLeavesStale() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var hand = session.ActiveLayer!;
        var type = "p:guess";
        List<string> opened = [];
        List<bool> rowRerunOffered = [];
        var go = true;
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            if (context.Input.Types.Count > 1)
            {
                context.Input.Selected = context.Input.Types.Single(t => t.Id == type);
            }
            opened.Add(context.Input.Selected.Id);
            rowRerunOffered.Add(project.Layers.Build.CanExecute.FirstAsync().Wait());
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().SingleOrDefault()?.IsOn = true;
            foreach (var group in context.Input.Selected.Groups)
            {
                group.Selected = TraitGroupChoiceViewModel.Options.Single(o => o.Choice == GroupChoice.Replace);
            }
            context.SetOutput(go);
        });
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        type = "r:marks";
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Project.Layers.Count == 3, "both runs' layers").ConfigureAwait(true);
        List<string> runs = [.. session.Project.Enabled(session.LayerOrder).Where(l => l.Run is not null).Select(l => l.Id)];
        async Task Stale(string name)
        {
            session.Activate(hand);
            await project.Act.Execute([new AddRule(new Edit(fixture.Armor, new SetName(name)))]).ToTask().ConfigureAwait(true);
            runs.ShouldAllBe(l => session.StalenessOf(l).Stale);
        }
        await Stale("Changed").ConfigureAwait(true);
        opened.Clear();

        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);

        opened.ShouldBe(["p:guess", "r:marks"]);
        rowRerunOffered.TakeLast(2).ShouldBe([false, false]);
        runs.ShouldAllBe(l => !session.StalenessOf(l).Stale);
        var ran = runs.Select(l => session.Project.Layers.Single(x => x.Id == l).Run!.Ran).ToList();
        ran[0].ShouldBeLessThanOrEqualTo(ran[1]);

        await Stale("Changed again").ConfigureAwait(true);
        opened.Clear();
        go = false;

        await project.BuildAll.Execute().ToTask().ConfigureAwait(true);

        opened.ShouldBe(["p:guess"]);
        runs.ShouldAllBe(l => session.StalenessOf(l).Stale);
    });

    [Fact]
    public Task ARunThatPicksNothingStillShowsItsResultAndMakesNoLayer() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "r:marks");
            context.SetOutput(true);
        });
        RecipeRunResult? shown = null;
        using var result = project.ShowRunResult.RegisterHandler(context =>
        {
            shown = context.Input;
            context.SetOutput(false);
        });

        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);

        shown.ShouldNotBeNull();
        (shown.Recipe, shown.Unchanged, shown.Clashes.Count, shown.Problems.Count).ShouldBe(("Marks", true, 0, 0));
        shown.Counts.ShouldBe([new RecipeRunCount("Armor", 0, 1)]);
        shown.Types.ShouldBeEmpty();
        project.Session!.Project.Layers.ShouldHaveSingleItem();
    });

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game, Fixture fixture)
    {
        var project = ProjectSetup.Open(game.Write(), patchers: [fixture.Run, fixture.Other, fixture.Marks]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        return project;
    }

    // an armor whose plugin gives it Old; p's run-only Recipe (type Guesses) sets Old or Fresh (group G) and picks Fresh; q's always-on one picks
    // Extra (group H), and its Weapons type is for weapons only; r's Marks type picks Marked (group M) only with its setting on
    private sealed class Fixture
    {
        private static readonly ToggleSetting Mark = new("mark", "Mark", false);

        private int _asked;

        private Fixture(FormKey armor, FormKey old, FormKey fresh, FormKey extra, FormKey marked)
        {
            (Armor, Old) = (armor, old);
            Run = new FakePatcher("p", [new FakeKeywordTrait("old", old, group: "G"), new FakeKeywordTrait("fresh", fresh, group: "G")], [new FakeRecipe("guess", _ =>
            {
                Interlocked.Increment(ref _asked);
                return ["p:fresh"];
            }, new HashSet<string> { "p:old", "p:fresh" }, runOnly: true, type: new RecipeType("p:guess", "Guesses"))]);
            Other = new FakePatcher("q", [new FakeKeywordTrait("extra", extra, group: "H")],
            [
                new FakeRecipe("extra", _ => ["q:extra"], new HashSet<string> { "q:extra" }),
                new FakeRecipe("weapons", _ => [], type: new RecipeType("q:weapons", "Weapons"), recordTypes: new HashSet<string> { "Weapon" }),
            ]);
            Marks = new FakePatcher("r", [new FakeKeywordTrait("marked", marked, group: "M")],
                [new FakeRecipe("marks", _ => ["r:marked"], new HashSet<string> { "r:marked" }, runOnly: true, type: new RecipeType("r:marks", "Marks"), settings: [Mark], when: a => a.Value(Mark))]);
        }

        public FormKey Armor { get; }

        public FormKey Old { get; }

        public FakePatcher Run { get; }

        public FakePatcher Other { get; }

        public FakePatcher Marks { get; }

        /// <summary>How many times the run-only Recipe was asked while being run.</summary>
        public int Asked => _asked;

        public static Fixture Add(SkyrimMo2 game)
        {
            var armory = game.Mod("Armory");
            var (old, fresh, extra, marked) = (armory.Keywords.AddNew("Old"), armory.Keywords.AddNew("Fresh"), armory.Keywords.AddNew("Extra"), armory.Keywords.AddNew("Marked"));
            var armor = armory.Armors.AddNew("Tagged");
            armor.Name = "Tagged";
            armor.Keywords = [old.ToLink()];
            return new Fixture(armor.FormKey, old.FormKey, fresh.FormKey, extra.FormKey, marked.FormKey);
        }
    }
}
