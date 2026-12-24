// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using Shouldly;

namespace PatchStudio.Tests;

/// <summary>Closing a project, or binding it to another modlist, while it works or a change is on its way into it.</summary>
public sealed class ClosingProjectTests
{
    [Fact]
    public Task ClosingWhileWorkGoesOnAsksFirstAndCancellingLeavesTheWorkGoing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var gated = new GatedTraitPatcher();
        var main = await OpenAsync(game, gated).ConfigureAwait(true);
        using var project = main.Project!;
        List<Confirmation> asked = [];
        main.AskStopWork.RegisterHandler(context =>
        {
            asked.Add(context.Input);
            context.SetOutput(false);
        });
        var going = new TaskCompletionSource();
        var work = project.WorkAsync("Reading", _ => going.Task);

        main.HoldsClosing.ShouldBeTrue();
        await main.CloseProject.Execute().ToTask().ConfigureAwait(true);

        asked.ShouldHaveSingleItem().Text.ShouldContain(project.DisplayName);
        main.Project.ShouldBeSameAs(project);
        project.IsWorking.ShouldBeTrue();
        going.SetResult();
        (await work.ConfigureAwait(true)).ShouldBeTrue();
        project.IsWorking.ShouldBeFalse();
        main.HoldsClosing.ShouldBeFalse();
    });

    [Fact]
    public Task StoppingTheWorkClosesTheProjectOnlyOnceTheWorkHasEnded() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var gated = new GatedTraitPatcher();
        var main = await OpenAsync(game, gated).ConfigureAwait(true);
        using var project = main.Project!;
        main.AskStopWork.RegisterHandler(context => context.SetOutput(true));
        var going = new TaskCompletionSource();
        var work = project.WorkAsync("Reading", _ => going.Task);

        var closing = main.CloseProject.Execute().ToTask();
        main.Project.ShouldBeSameAs(project);
        closing.IsCompleted.ShouldBeFalse();
        going.SetResult();
        await closing.ConfigureAwait(true);

        (await work.ConfigureAwait(true)).ShouldBeFalse();
        main.Project.ShouldBeNull();
    });

    [Fact]
    public Task ClosingWhileAChangeIsOnItsWayAsksToSaveItAndCancellingKeepsIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var gated = new GatedTraitPatcher();
        var main = await OpenAsync(game, gated).ConfigureAwait(true);
        using var project = main.Project!;
        var asked = 0;
        main.AskToSave.RegisterHandler(context =>
        {
            asked++;
            context.SetOutput(null);
        });
        gated.Arm();
        var changing = project.Act.Execute([new ApplyTrait(GatedTraitPatcher.Trait, [plate.FormKey])]).ToTask();
        await Ui.Until(() => project.IsChanging, "the change on its way").ConfigureAwait(true);

        main.HoldsClosing.ShouldBeTrue();
        var closing = main.CloseProject.Execute().ToTask();
        asked.ShouldBe(0);
        gated.Release();
        await Task.WhenAll(changing, closing).ConfigureAwait(true);

        asked.ShouldBe(1);
        main.Project.ShouldBeSameAs(project);
        project.Session!.Replay.Traits[plate.FormKey].Keys.ShouldBe([GatedTraitPatcher.Trait]);
    });

    [Fact]
    public Task AChangeMadeWhileTheModlistIsChosenIsInTheReboundProject() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var gated = new GatedTraitPatcher();
        var main = await OpenAsync(game, gated).ConfigureAwait(true);
        var before = main.Project!;
        Task? changing = null;
        using var notices = main.WhenAnyValue(m => m.Project)
            .Subscribe(p => p?.ShowNotice.RegisterHandler(context => context.SetOutput(Unit.Default)));
        main.ChooseModlist.RegisterHandler(context =>
        {
            gated.Arm();
            changing = before.Act.Execute([new ApplyTrait(GatedTraitPatcher.Trait, [plate.FormKey])]).ToTask();
            context.SetOutput(context.Input.Choices.Single().Modlist);
        });

        var rebinding = main.Rebind.Execute().ToTask();
        await Ui.Until(() => changing is not null, "the modlist chosen").ConfigureAwait(true);
        gated.Release();
        await rebinding.ConfigureAwait(true);
        await changing!.ConfigureAwait(true);
        using var after = main.Project!;
        await Ui.Until(() => after.Session is not null, "the rebound project to open").ConfigureAwait(true);

        after.ShouldNotBeSameAs(before);
        after.Session!.Replay.Traits[plate.FormKey].Keys.ShouldBe([GatedTraitPatcher.Trait]);
    });

    internal static async Task<MainWindowViewModel> OpenAsync(SkyrimMo2 game, GatedTraitPatcher gated)
    {
        var main = new MainWindowViewModel(new PatcherLoadResult([new LoadedPatcher(gated, "gated")], []), MainWindowViewModelTests.Data(game.Write()));
        NewProjects.CreateUnder(main, game.Tree.Root);
        using (main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist)))
        {
            await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        }
        await Ui.Until(() => main.Project is { Session: not null, Busy.Working: false }, "the new project to open").ConfigureAwait(true);
        return main;
    }
}
