// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class MainWindowViewModelTests
{
    [Fact]
    public Task TurningAPatcherOffSavesItAndNewProjectsOpenWithoutIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var data = Data(game, game.Write());
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        main.ShowPatchers.RegisterHandler(context =>
        {
            context.Input.Patchers.Single(p => p.Name == BuiltPatchers.Get("vanilla").Manifest.Name).Enabled = false;
            context.SetOutput(Unit.Default);
        });
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));

        await main.ManagePatchers.Execute().ToTask().ConfigureAwait(true);
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);

        PatcherSettings.Load(data.PatcherSettings).Disabled.ShouldBe(["vanilla"]);
        main.Project!.Session!.Patchers.Sessions.Select(s => s.Patcher.Id).ShouldNotContain("vanilla");
        main.Project.Dispose();
    });

    [Fact]
    public Task ANewProjectSavedAndOpenedAgainKeepsItsChanges() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game, modlist));
        var file = game.Tree.Path("Armory" + ProjectFile.Extension);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickProjectToSave.RegisterHandler(context => context.SetOutput(file));
        main.PickProjectToOpen.RegisterHandler(context => context.SetOutput(file));

        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);

        main.Project.IsDirty.ShouldBeFalse();
        main.Project.Path.ShouldBe(file);
        var saved = main.Project;
        await main.OpenProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !ReferenceEquals(main.Project, saved) && main.Project?.Session is not null, "the saved project to open").ConfigureAwait(true);
        main.Project!.Path.ShouldBe(file);
        main.Project.ModlistName.ShouldBe(modlist.Name);
        main.Project.Project.Actions.ShouldBe([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])], Projects.Actions.Comparer);
        main.Project.Dispose();
    });

    // the user's files in the test's own folder, with the modlist stored and nothing discovered
    private static UserData Data(SkyrimMo2 game, Modlist modlist)
    {
        var modlists = game.Tree.Path("config/modlists.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(modlists)!);
        ModlistStore.Save(modlists, new StoredModlists([modlist], [], ReadOnly: false));
        return new UserData(modlists, game.Tree.Path("config/patchers.xml"), () => []);
    }
}
