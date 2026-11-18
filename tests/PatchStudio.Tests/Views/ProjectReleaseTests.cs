// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ProjectReleaseTests
{
    [Fact]
    public Task ANewProjectLetsTheOldProjectsSessionGoOnceItsPanelsHaveShownIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        var modlist = game.Write();
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), Data(game, modlist));
        var window = new MainWindow { ViewModel = main, Width = 1400, Height = 900 };
        window.Show();
        await Ui.Until(() => window.IsLoaded, "the window to load").ConfigureAwait(true);
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));

        var first = await Opened(main, window).ConfigureAwait(true);
        await Opened(main, window).ConfigureAwait(true);

        for (var i = 0; i < 10 && first.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(50).ConfigureAwait(true);
        }
        first.IsAlive.ShouldBeFalse();
        window.Close();
    });

    // a new project with its armor selected and on screen, and a weak reference to its session
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference> Opened(MainWindowViewModel main, Window window)
    {
        var previous = main.Project;
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        ProjectSetup.PickKind(main.Project!);
        await Ui.Until(() => main.Project != previous && main.Project?.Session is not null && main.Project.Records!.Rows.Count == 1, "the new project to open")
            .ConfigureAwait(true);
        ProjectSetup.Select(main.Project!, main.Project!.Records!.Rows.Single());
        await Ui.Until(() => main.Project.Traits!.Summary is not null && window.GetVisualDescendants().OfType<CheckBox>().Any(), "the Traits on screen")
            .ConfigureAwait(true);
        return new WeakReference(main.Project.Session);
    }

    private static UserData Data(SkyrimMo2 game, Modlist modlist)
    {
        var modlists = game.Tree.Path("config/modlists.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(modlists)!);
        ModlistStore.Save(modlists, new StoredModlists([modlist], [], ReadOnly: false));
        return new UserData(modlists, game.Tree.Path("config/settings.xml"), game.Tree.Path("config/gui.xml"), () => []);
    }
}
