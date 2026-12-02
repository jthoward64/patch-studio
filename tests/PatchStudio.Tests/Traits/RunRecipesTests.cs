// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Running Recipes on the records acted on from the record list, through the Run Recipes dialog.</summary>
public sealed class RunRecipesTests
{
    [Fact]
    public Task RunsOnlyTheTickedRecipesAndReplacesWhatTheRecordsHadInAGroupSetToReplaceAsOneStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            var run = context.Input;
            run.Recipes.Single(r => r.Recipe.QualifiedName == "q:extra").IsChecked = false;
            run.Groups.Select(g => g.Group).ShouldBe(["G"]);
            run.Groups.Single().Selected = TraitGroupChoiceViewModel.Options.Single(o => o.Choice == GroupChoice.Replace);
            context.SetOutput(true);
        });

        await project.Records!.RunRecipes.Execute(null).ToTask().ConfigureAwait(true);

        await Ui.Until(
            () => project.Session!.Replay.Traits.GetValueOrDefault(fixture.Armor)?.ContainsKey("p:fresh") == true, "the run's Trait",
            () => string.Join("; ", project.Problems.Select(p => p.Text))).ConfigureAwait(true);
        project.Session!.Replay.Traits[fixture.Armor].Keys.ShouldBe(["p:fresh"]);
        project.Project.Actions.OfType<AddRule>().SelectMany(a => a.Rule.Changes).ShouldContain(new RemoveKeyword(new KeywordForm(fixture.Old)));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        project.Project.Actions.ShouldBeEmpty();
    });

    [Fact]
    public Task OpensOnDefaultsEachTimeAndCancellingRunsNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        List<RunRecipesViewModel> shown = [];
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            shown.Add(context.Input);
            context.Input.Recipes[0].IsChecked = false;
            context.Input.FollowOns = false;
            context.SetOutput(false);
        });

        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
        await project.RunRecipesFor.Execute([.. project.Records.Rows]).ToTask().ConfigureAwait(true);

        shown.Count.ShouldBe(2);
        project.Project.Actions.ShouldBeEmpty();
        fixture.Asked.ShouldBe(0);
        var second = new RunRecipesViewModel(project.Session!.Patchers, 1);
        second.Recipes.ShouldAllBe(r => r.IsChecked);
        second.Groups.Select(g => (g.Group, g.Selected.Choice)).ShouldBe([("G", GroupChoice.Skip), ("H", GroupChoice.Skip)]);
        (second.Sex.Sex, second.FollowOns).ShouldBe((null, true));
        var ask = second.Ask(project.Session.Patchers);
        (ask.Running, ask.Passes, ask.Skipped.Count, ask.Replaced.Count).ShouldBe((true, SuggestionStates.Passes, 2, 0));
    });

    [Fact]
    public Task AcceptingSuggestionsLeavesARunOnlyRecipeOut() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);

        await project.Records!.AcceptSuggestions.Execute(null).ToTask().ConfigureAwait(true);

        await Ui.Until(() => project.Session!.Replay.Traits.ContainsKey(fixture.Armor), "the accepted suggestion").ConfigureAwait(true);
        project.Session!.Replay.Traits[fixture.Armor].Keys.ShouldBe(["q:extra"]);
        fixture.Asked.ShouldBe(0);
    });

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game, Fixture fixture)
    {
        var project = ProjectSetup.Open(game.Write(), patchers: [fixture.Run, fixture.Other]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        return project;
    }

    // an armor whose plugin gives it Old; p's run-only Recipe sets Old or Fresh (group G) and picks Fresh; q's always-on one picks Extra (group H)
    private sealed class Fixture
    {
        private int _asked;

        private Fixture(FormKey armor, FormKey old, FormKey fresh, FormKey extra)
        {
            (Armor, Old) = (armor, old);
            Run = new FakePatcher("p", [new FakeKeywordTrait("old", old, group: "G"), new FakeKeywordTrait("fresh", fresh, group: "G")], [new FakeRecipe("guess", _ =>
            {
                Interlocked.Increment(ref _asked);
                return ["p:fresh"];
            }, new HashSet<string> { "p:old", "p:fresh" }, runOnly: true)]);
            Other = new FakePatcher("q", [new FakeKeywordTrait("extra", extra, group: "H")], [new FakeRecipe("extra", _ => ["q:extra"], new HashSet<string> { "q:extra" })]);
        }

        public FormKey Armor { get; }

        public FormKey Old { get; }

        public FakePatcher Run { get; }

        public FakePatcher Other { get; }

        /// <summary>How many times the run-only Recipe was asked while being run.</summary>
        public int Asked => _asked;

        public static Fixture Add(SkyrimMo2 game)
        {
            var armory = game.Mod("Armory");
            var (old, fresh, extra) = (armory.Keywords.AddNew("Old"), armory.Keywords.AddNew("Fresh"), armory.Keywords.AddNew("Extra"));
            var armor = armory.Armors.AddNew("Tagged");
            armor.Name = "Tagged";
            armor.Keywords = [old.ToLink()];
            return new Fixture(armor.FormKey, old.FormKey, fresh.FormKey, extra.FormKey);
        }
    }
}
