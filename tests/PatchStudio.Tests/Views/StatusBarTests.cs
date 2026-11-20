// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class StatusBarTests
{
    [Fact]
    public Task AFailureReadsInTheDangerColourBehindAWarningSign() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var data = new UserData(game.Tree.Path("modlists.xml"), game.Tree.Path("settings.xml"), game.Tree.Path("gui.xml"), () => []);
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        var window = new MainWindow { ViewModel = main };
        var file = game.Tree.File("Broken" + ProjectFile.Extension, "<not a project");
        main.PickProjectToOpen.RegisterHandler(context => context.SetOutput(file));
        window.Show();
        var text = window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "StatusText");
        TextBlock Sign(string glyph) => window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == glyph);
        Sign("⚠").IsVisible.ShouldBeFalse();

        ((System.Windows.Input.ICommand)main.OpenProject).Execute(null);
        await Ui.Until(() => text.Text?.Contains(file, StringComparison.Ordinal) == true, "the failure on screen").ConfigureAwait(true);

        window.TryFindResource("TextDanger", window.ActualThemeVariant, out var danger).ShouldBeTrue();
        text.Foreground.ShouldBeSameAs(danger);
        (Sign("⚠").IsVisible, Sign("✓").IsVisible).ShouldBe((true, false));
        window.Close();
    });
}
