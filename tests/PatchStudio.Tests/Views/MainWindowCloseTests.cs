// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using System.Xml.Linq;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using Mutagen.Bethesda;
using PatchStudio.ViewModels;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class MainWindowCloseTests
{
    [Fact]
    public Task ClosingTheWindowKeepsWhereTheUserLeftOffToTheLastMomentAndTheProjectToReopen() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var data = MainWindowViewModelTests.Data(game.Write());
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        var window = new MainWindow { ViewModel = main, Width = 1200, Height = 800 };
        window.Show();
        await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path("Armory")));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project is { Session: not null, Busy.Working: false }, "the new project to open").ConfigureAwait(true);
        var project = main.Project!;
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !main.HoldsClosing, "nothing to ask").ConfigureAwait(true);

        // sooner than it is kept by itself
        project.Records!.Search = "plate";
        window.Close();

        window.IsVisible.ShouldBeFalse();
        data.LeftOff.Load(project.Path).ShouldNotBeNull().Records.Search.ShouldBe("plate");
        PatchStudio.Settings.GuiSettings.Load(data.Gui).LastProject.ShouldBe(project.Path);
        project.Dispose();
    });

    [Fact]
    public Task ClosingWithChangesWhoseSaveFailsSaysWhyAndKeepsTheWindowAndTheFileAsTheyWere() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), MainWindowViewModelTests.Data(game.Write()));
        var window = new MainWindow { ViewModel = main, Width = 1200, Height = 800 };
        window.Show();
        await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
        var folder = game.Tree.Path("Armory");
        var file = Path.Combine(folder, ProjectFolder.ManifestFile);
        // registered after the window's own, so these answer instead of its dialogs
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(folder));
        var asked = 0;
        main.AskToSave.RegisterHandler(context =>
        {
            asked++;
            context.SetOutput(true);
        });
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        await main.Project!.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project.IsDirty, "the change").ConfigureAwait(true);
        // a newer PatchStudio saves the same file meanwhile
        var newer = XDocument.Load(file);
        newer.Root!.SetAttributeValue("version", 1000);
        newer.Save(file);
        var onDisk = await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken).ConfigureAwait(true);

        window.Close();
        await Ui.Until(() => asked == 1 && main.Status is not null, "the save to be tried").ConfigureAwait(true);

        window.IsVisible.ShouldBeTrue();
        main.Project.IsDirty.ShouldBeTrue();
        main.Status!.Tone.ShouldBe(StatusTone.Error);
        main.Status.Text.ShouldContain(Path.GetFileName(file));
        (await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe(onDisk);
        main.Project.Dispose();
    });
}
