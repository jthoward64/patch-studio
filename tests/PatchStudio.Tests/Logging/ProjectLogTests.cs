// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using Mutagen.Bethesda;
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
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), MainWindowViewModelTests.Data(game, modlist));
        var file = game.Tree.Path("Armory" + ProjectFile.Extension);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickProjectToSave.RegisterHandler(context => context.SetOutput(file));
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));
        using var log = LogCapture.Start();
        var name = ModlistNames.Of(modlist);

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("gone:Trait", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.ProblemSummary is not null, "the problem with the gone Trait").ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        await main.Project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the undo").ConfigureAwait(true);
        await main.CloseProject.Execute().ToTask().ConfigureAwait(true);

        main.Project.ShouldBeNull();
        InOrder(log.Text,
            $"info Project: New project on modlist {name}; plugins only: False; taking in installed rules: False",
            $"info Project: Showing project {name} on modlist {name} from (null); read only: False",
            $"info Project: Doing: apply Trait gone:Trait to [{plate.FormKey}]",
            "info Project: The project has 1 problems",
            "dbug Project: Problem: ",
            $"info Project: Saved project to {file}",
            "info Project: Undoing",
            "info Project: Unsaved changes to Armory: discard",
            "info Project: Closed project Armory");
        log.Text.ShouldMatch(@"dbug Project: Problem: .*gone:Trait");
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
