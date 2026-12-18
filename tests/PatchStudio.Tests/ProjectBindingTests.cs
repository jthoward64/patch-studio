// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class ProjectBindingTests
{
    [Fact]
    public Task AFolderReopensOnTheModlistItWasBoundToHereWithoutAskingAndUnboundOnlyWhenAskedAndRefused() => Headless.Run(async () =>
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

        var again = Window(modlist, config);
        var asked = 0;
        again.ChooseModlist.RegisterHandler(context =>
        {
            asked++;
            context.SetOutput(null);
        });
        again.RecentProjects.ShouldBe([folder]);
        await again.OpenRecent.Execute(folder).ToTask().ConfigureAwait(true);
        await Ui.Until(() => again.Project?.Session is not null, "the project on its modlist").ConfigureAwait(true);
        asked.ShouldBe(0);
        again.Project!.ReadOnly.ShouldBeFalse();
        again.Project.Session!.Replay.Problems.ShouldBeEmpty();
        again.Project.Dispose();

        File.Delete(Path.Combine(config, "gui.xml"));
        var unbound = Window(modlist, config);
        ModlistPickerViewModel? picker = null;
        unbound.ChooseModlist.RegisterHandler(context =>
        {
            picker = context.Input;
            context.SetOutput(null);
        });
        unbound.PickProjectToOpen.RegisterHandler(context => context.SetOutput(folder));
        await unbound.OpenProject.Execute().ToTask().ConfigureAwait(true);

        picker.ShouldNotBeNull().IsNewProject.ShouldBeFalse();
        (picker.Title, picker.Choices.ShouldHaveSingleItem().Modlist.Id).ShouldBe((Strings.BindModlistTitle, modlist.Id));
        var open = unbound.Project.ShouldNotBeNull();
        (open.Session, open.ReadOnly, open.Error).ShouldBe((null, true, Strings.ProjectUnbound));
        open.Layers.Sections.ShouldHaveSingleItem().Children.OfType<LayerRow>().ShouldHaveSingleItem().Name.ShouldBe("Armory");
        open.Layers.Targets.ShouldBeEmpty();
        open.Dispose();
    });

    [Fact]
    public Task RebindingKeepsTheProjectsChangesBindsTheFolderAndSaysOnceWhatTheModlistLacks() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var folder = game.Tree.Path("Armory");
        var config = TestTemp.Path("config");
        var main = Window(modlist, config);
        var answers = new Queue<Modlist?>([modlist, null, modlist]);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(answers.Dequeue()));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(folder));
        main.PickProjectToOpen.RegisterHandler(context => context.SetOutput(folder));
        NoticeList? notice = null;
        using var notices = main.WhenAnyValue(m => m.Project).WhereNotNull()
            .Subscribe(p => p.ShowNotice.RegisterHandler(context =>
            {
                notice = context.Input;
                context.SetOutput(Unit.Default);
            }));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        File.Delete(Path.Combine(config, "gui.xml"));
        main.Project.Dispose();
        var unbound = Window(modlist, config);
        unbound.ChooseModlist.RegisterHandler(context => context.SetOutput(answers.Dequeue()));
        unbound.PickProjectToOpen.RegisterHandler(context => context.SetOutput(folder));
        using var unboundNotices = unbound.WhenAnyValue(m => m.Project).WhereNotNull()
            .Subscribe(p => p.ShowNotice.RegisterHandler(context =>
            {
                notice = context.Input;
                context.SetOutput(Unit.Default);
            }));
        await unbound.OpenProject.Execute().ToTask().ConfigureAwait(true);
        unbound.Project!.Session.ShouldBeNull();

        await unbound.Rebind.Execute().ToTask().ConfigureAwait(true);

        var rebound = unbound.Project!;
        rebound.Session.ShouldNotBeNull().Project.Actions(TestOrder.Plain).Count.ShouldBe(1);
        rebound.ReadOnly.ShouldBeFalse();
        rebound.Session.Replay.Problems.ShouldBeEmpty();
        notice.ShouldNotBeNull().Intro.ShouldBe(Formats.Format(Formats.RebindSummary, ModlistNames.Of(modlist), 0, 0));
        Window(modlist, config).RecentProjects.ShouldBe([folder]);
        rebound.Dispose();
    });

    private static MainWindowViewModel Window(Modlist modlist, string config) =>
        new(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), MainWindowViewModelTests.Data(modlist, config));
}
