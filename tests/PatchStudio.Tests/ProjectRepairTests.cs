// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels;
using Shouldly;

namespace PatchStudio.Tests;

/// <summary>Opening a project an unexpected close left runs in asks to repair it first.</summary>
public sealed class ProjectRepairTests
{
    [Fact]
    public Task CancelOpensNothingAndKeepsWhatWasLeftYesRemovesItAndOpensAndARepairedFolderIsNotAskedAbout() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var folder = game.Tree.Path("Armory");
        var config = TestTemp.Path("config");
        var first = Window(modlist, config);
        first.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        first.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(folder));
        await first.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => first.Project?.Session is not null, "the new project").ConfigureAwait(true);
        await first.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await first.SaveProject.Execute().ToTask().ConfigureAwait(true);
        first.Project.Dispose();
        var left = game.Tree.File("Armory/runs/.staging-left/records/a.yaml", "half");

        var asked = 0;
        MainWindowViewModel Answering(bool repair)
        {
            var window = Window(modlist, config);
            window.AskRepair.RegisterHandler(context =>
            {
                asked++;
                context.SetOutput(repair);
            });
            return window;
        }

        var cancelled = Answering(false);
        await cancelled.OpenRecent.Execute(folder).ToTask().ConfigureAwait(true);
        asked.ShouldBe(1);
        cancelled.Project.ShouldBeNull();
        File.Exists(left).ShouldBeTrue();

        var repaired = Answering(true);
        await repaired.OpenRecent.Execute(folder).ToTask().ConfigureAwait(true);
        await Ui.Until(() => repaired.Project?.Session is not null, "the repaired project").ConfigureAwait(true);
        (asked, Directory.Exists(game.Tree.Path("Armory/runs/.staging-left"))).ShouldBe((2, false));
        repaired.Project!.Project.Actions(TestOrder.Plain).Count.ShouldBe(1);
        repaired.Project.Dispose();

        var again = Answering(true);
        await again.OpenRecent.Execute(folder).ToTask().ConfigureAwait(true);
        await Ui.Until(() => again.Project?.Session is not null, "the project again").ConfigureAwait(true);
        asked.ShouldBe(2);
        again.Project!.Dispose();
    });

    private static MainWindowViewModel Window(Modlist modlist, string config) =>
        new(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), MainWindowViewModelTests.Data(modlist, config));
}
