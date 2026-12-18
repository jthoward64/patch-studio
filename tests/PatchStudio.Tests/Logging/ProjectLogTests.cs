// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Logging;

[Collection(GlobalLog.Name)]
public sealed class ProjectLogTests
{
    [Fact]
    public Task AProjectsLifeIsLoggedFromCreatingItThroughChangesProblemsAndSavingToClosingIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), MainWindowViewModelTests.Data(modlist));
        var file = game.Tree.Path("Armory");
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(file));
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));
        using var log = LogCapture.Start();
        var name = ModlistNames.Of(modlist);

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("gone:Trait", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await main.Project!.CarryOut.Execute(new Contract.Health.RerunLayer("gone")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.ProblemSummary is not null, "the fix that cannot be carried out").ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        await main.Project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the undo").ConfigureAwait(true);
        await main.CloseProject.Execute().ToTask().ConfigureAwait(true);

        main.Project.ShouldBeNull();
        InOrder(log.Text,
            $"info Project: New project on modlist {name}; taking in installed rules: False",
            $"info Project: Showing project Armory on modlist {name} from {file}; read only: False",
            $"info Project: Doing: apply Trait gone:Trait to [{plate.FormKey}]",
            "info Project: The project has 1 problems",
            "dbug Project: Problem: ",
            $"info Project: Saved project to {file}",
            "info Project: Undoing",
            "info Project: Unsaved changes to Armory: discard",
            "info Project: Closed project Armory");
        log.Text.ShouldContain($"dbug Project: Problem: {Strings.HealthFixGone}");
    });

    [Fact]
    public void EachKindOfWorkIsLoggedOnceWhenItStartsAndOnceWhenItEnds()
    {
        using var log = LogCapture.Start();
        var time = new HistoricalScheduler();
        using var work = new Subject<BusyWork?>();
        using var overlay = new BusyOverlay(work, time);
        void Tell(BusyWork? value)
        {
            work.OnNext(value);
            time.AdvanceBy(TimeSpan.FromTicks(1));
        }

        Tell(new BusyWork("Reading", null));
        Tell(new BusyWork("Scanning", 0.25));
        Tell(new BusyWork("Scanning", 0.5));
        Tell(null);

        log.Text.Split(Environment.NewLine).Where(l => l.Contains(" Work: ", StringComparison.Ordinal)).Select(l => System.Text.RegularExpressions.Regex.Replace(l[13..], @"\d+ ms", "N ms")).ShouldBe([
            "info Work: Busy: Reading",
            "info Work: No longer busy, after Reading for N ms",
            "info Work: Busy: Scanning",
            "info Work: No longer busy, after Scanning for N ms",
        ]);
    }

    [Fact]
    public async Task AQuestionIsLoggedWithItsAnswer()
    {
        using var log = LogCapture.Start();
        var question = new Interaction<string, bool>();
        using var answering = question.RegisterHandler(context => context.SetOutput(true));

        await question.AskAsync("Drop the flags?");

        log.Text.ShouldContain("info Work: Asked 'Drop the flags?': True");
    }

    [Fact]
    public void ARequestThatFailsIsLoggedWithWhatWasAskedAndTheFailure()
    {
        using var log = LogCapture.Start();
        using var requests = new Subject<string>();
        using var _ = requests.Latest((r, _) => Task.FromException<int>(new InvalidOperationException("unreadable"))).Subscribe(_ => { });

        requests.OnNext("Iron Sword");

        log.Text.ShouldContain($"warn Work: Could not answer 'Iron Sword'{Environment.NewLine}System.InvalidOperationException: unreadable");
    }

    [Fact]
    public Task ARecipeRunIsLoggedWithItsSettingsAndRecordsAndShowsWhatItChangedOfEachType() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var tag = armory.Keywords.AddNew("Tag");
        var cuirass = armory.Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        var plain = armory.Armors.AddNew("Plain");
        plain.Name = "Plain";
        var sword = armory.Weapons.AddNew("Sword");
        sword.Name = "Sword";
        var mark = new ToggleSetting("mark", "Mark", false);
        var patcher = new FakePatcher(
            "p", [new FakeKeywordTrait("tag", tag.FormKey)],
            [new FakeRecipe("guess", r => r.FormKey == plain.FormKey ? [] : ["p:tag"], new HashSet<string> { "p:tag" }, runOnly: true, type: new RecipeType("p:guess", "Guesses"), settings: [mark])]);
        using var project = ProjectSetup.Open(game.Write(), kind: RecordKinds.AllName, patchers: [patcher]);
        await Ui.Until(() => project.Records!.Rows.Count(r => r.Name is "Cuirass" or "Plain" or "Sword") == 3, "the armors and the weapon listed").ConfigureAwait(true);
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "p:guess");
            context.Input.Selected.Settings.OfType<ToggleSettingViewModel>().Single().IsOn = true;
            context.SetOutput(true);
        });
        RecipeRunResult? shown = null;
        using var result = project.ShowRunResult.RegisterHandler(context =>
        {
            shown = context.Input;
            context.SetOutput(false);
        });
        using var log = LogCapture.Start();

        await project.RunRecipesFor.Execute([.. project.Records!.Rows.Where(r => r.Name is "Cuirass" or "Plain" or "Sword")]).ToTask().ConfigureAwait(true);

        shown.ShouldNotBeNull();
        (shown.Recipe, shown.Changed, shown.Asked, shown.Made, shown.Unchanged).ShouldBe(("Guesses", 2, 3, 0, false));
        shown.Counts.ShouldBe([new RecipeRunCount("Armor", 1, 2), new RecipeRunCount("Weapon", 1, 1)]);
        log.Text.ShouldMatch(@"info Project: Running Recipe Guesses \(p:guess \S+\) on Armor 2, Weapon 1 with settings mark=true");
        log.Text.ShouldContain("info Project: Recipe Guesses changed 2 of 3 records, made 0; clashes: 0, meshes not read: 0");
    });

    private static void InOrder(string text, params string[] expected)
    {
        var at = 0;
        foreach (var line in expected)
        {
            var found = text.IndexOf(line, at, StringComparison.Ordinal);
            found.ShouldBeGreaterThanOrEqualTo(0, $"'{line}' after position {at} of:{Environment.NewLine}{text}");
            at = found + line.Length;
        }
    }
}
