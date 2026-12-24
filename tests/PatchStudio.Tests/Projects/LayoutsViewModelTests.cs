// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Settings;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>The layouts settings page over a project whose layouts are kept in the test's own folder.</summary>
public sealed class LayoutsViewModelTests
{
    private static readonly LayoutChoice Standard = new(true, LayoutLibrary.StandardPreset);

    [Fact]
    public Task ALayoutThatCannotBeWrittenSaysWhyAndKeepsTheNameTyped() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        // where the folder of saved layouts would go
        game.Tree.File("layouts/layouts", "a file");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var window = new Window { Width = 1200, Height = 800, Content = new ProjectView { DataContext = project } };
        window.Show();
        var dialog = new LayoutsViewModel(project) { NewName = "Tall" };

        dialog.Save.Run();
        await Ui.Until(() => dialog.Error is not null, "the failure to show").ConfigureAwait(true);

        dialog.NewName.ShouldBe("Tall");
        dialog.Layouts.ShouldAllBe(l => l.Choice.Preset);
        window.Close();
    });

    [Fact]
    public Task SavedLayoutsListAfterThePresetsAndOneMadeTheDefaultIsKept() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Tree.File("layouts/layouts/Wide.xml", "<layout/>");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var dialog = new LayoutsViewModel(project);

        dialog.Layouts.Select(l => l.Choice).ShouldBe([.. LayoutLibrary.Presets.Select(p => new LayoutChoice(true, p)), new LayoutChoice(false, "Wide")]);
        dialog.Layouts.Single(l => l.IsDefault).Choice.ShouldBe(Standard);
        dialog.Selected = dialog.Layouts.Single(l => l.Name == "Wide");
        await dialog.MakeDefault.Execute().ToTask().ConfigureAwait(true);

        dialog.Layouts.Single(l => l.IsDefault).Name.ShouldBe("Wide");
        dialog.Selected!.Name.ShouldBe("Wide");
        new LayoutLibrary(game.Tree.Path("layouts")).Default.ShouldBe(new LayoutChoice(false, "Wide"));
    });

    [Fact]
    public Task DeletingTheDefaultSavedLayoutFallsBackToTheStandardOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Tree.File("layouts/layouts/Wide.xml", "<layout/>");
        game.Tree.File("layouts/layouts/default.txt", "saved:Wide");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var dialog = new LayoutsViewModel(project);
        bool? canDeletePreset = null;
        dialog.Selected = dialog.Layouts[0];
        using (dialog.Delete.CanExecute.Subscribe(c => canDeletePreset = c))
        {
            canDeletePreset.ShouldBe(false);
        }

        dialog.Selected = dialog.Layouts.Single(l => l.Name == "Wide");
        await dialog.Delete.Execute().ToTask().ConfigureAwait(true);

        File.Exists(game.Tree.Path("layouts/layouts/Wide.xml")).ShouldBeFalse();
        dialog.Layouts.Select(l => l.Name).ShouldNotContain("Wide");
        dialog.Layouts.Single(l => l.IsDefault).Choice.ShouldBe(Standard);
    });

    [Fact]
    public Task SavingAsksTheViewToWriteTheLayoutUnderAUsableName() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        // as the project view answers it
        project.SaveLayout.RegisterHandler(context =>
        {
            game.Tree.File(Path.GetRelativePath(game.Tree.Root, project.Layouts.PathOf(context.Input)!), "<layout/>");
            context.SetOutput(Unit.Default);
        });
        var dialog = new LayoutsViewModel(project);
        bool? canSave = null;
        using var watch = dialog.Save.CanExecute.Subscribe(c => canSave = c);

        dialog.NewName = "..";
        canSave.ShouldBe(false);
        dialog.NewName = " Tall ";
        canSave.ShouldBe(true);
        await dialog.Save.Execute().ToTask().ConfigureAwait(true);

        dialog.NewName.ShouldBeEmpty();
        dialog.Selected!.Choice.ShouldBe(new LayoutChoice(false, "Tall"));
        File.Exists(game.Tree.Path("layouts/layouts/Tall.xml")).ShouldBeTrue();
    });

    [Fact]
    public Task WithNoNameTypedSavingOverwritesTheSavedLayoutSelectedWhichTheNameBoxShows() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Tree.File("layouts/layouts/Wide.xml", "<old/>");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        List<string> asked = [];
        project.SaveLayout.RegisterHandler(context =>
        {
            asked.Add(context.Input);
            game.Tree.File(Path.GetRelativePath(game.Tree.Root, project.Layouts.PathOf(context.Input)!), "<layout/>");
            context.SetOutput(Unit.Default);
        });
        var dialog = new LayoutsViewModel(project);
        bool? canSave = null;
        using var watch = dialog.Save.CanExecute.Subscribe(c => canSave = c);
        canSave.ShouldBe(false);

        dialog.Selected = dialog.Layouts.Single(l => l.Choice == Standard);
        canSave.ShouldBe(false);
        dialog.NamePlaceholder.ShouldBe(Resources.Strings.LayoutsNewName);
        dialog.Selected = dialog.Layouts.Single(l => l.Name == "Wide");
        canSave.ShouldBe(true);
        dialog.NamePlaceholder.ShouldBe("Wide");
        await dialog.Save.Execute().ToTask().ConfigureAwait(true);

        asked.ShouldBe(["Wide"]);
        (await File.ReadAllTextAsync(game.Tree.Path("layouts/layouts/Wide.xml"), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe("<layout/>");
        dialog.Selected!.Name.ShouldBe("Wide");

        // a name typed still saves under it
        dialog.NewName = "Tall";
        await dialog.Save.Execute().ToTask().ConfigureAwait(true);
        asked.ShouldBe(["Wide", "Tall"]);
    });

    [Fact]
    public Task TheViewMenuOffersThePresetsThenTheSavedLayoutsAsReadWhenOpenedAndLoadsOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Tree.File("layouts/layouts/Wide.xml", "<layout/>");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        LayoutChoice? applied = null;
        using var watch = project.ApplyLayout.Subscribe(c => applied = c);

        project.ReadLayoutMenu();
        project.LayoutMenu.Select(e => e.Choice).ShouldBe([.. LayoutLibrary.Presets.Select(p => new LayoutChoice(true, p)), new LayoutChoice(false, "Wide")]);
        game.Tree.File("layouts/layouts/Tall.xml", "<layout/>");
        project.LayoutMenu.Select(e => e.Name).ShouldNotContain("Tall");
        project.ReadLayoutMenu();
        project.LayoutMenu.Select(e => e.Name).ShouldContain("Tall");

        await project.ApplyLayout.Execute(project.LayoutMenu.Single(e => e.Name == "Wide").Choice).ToTask().ConfigureAwait(true);
        await Ui.Until(() => applied is not null, "the project to be handed the layout").ConfigureAwait(true);
        applied.ShouldBe(new LayoutChoice(false, "Wide"));
    });

    [Fact]
    public Task ApplyingHandsTheChosenLayoutToTheProject() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        LayoutChoice? applied = null;
        using var watch = project.ApplyLayout.Subscribe(c => applied = c);
        var dialog = new LayoutsViewModel(project);
        dialog.Selected = dialog.Layouts.Single(l => l.Choice == new LayoutChoice(true, LayoutLibrary.StackedPreset));

        await dialog.ApplyLayout.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => applied is not null, "the project to be handed the layout").ConfigureAwait(true);

        applied.ShouldBe(new LayoutChoice(true, LayoutLibrary.StackedPreset));
    });
}
