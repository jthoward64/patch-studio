// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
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
        var file = game.Tree.File("Broken", "<not a project");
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PatchersAreMentionedOnlyWhenOneFailedToLoad(bool broken) => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        var patchers = Directory.CreateDirectory(game.Tree.Path("patchers"));
        if (broken)
        {
            patchers.CreateSubdirectory("Broken");
        }
        var data = new UserData(game.Tree.Path("modlists.xml"), game.Tree.Path("settings.xml"), game.Tree.Path("gui.xml"), () => []);
        var window = new MainWindow { ViewModel = new MainWindowViewModel(PatcherLoader.LoadAll(patchers.FullName), data) };
        window.Show();

        var summary = window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PatcherSummary");
        summary.IsVisible.ShouldBe(broken);
        (summary.Text ?? "").ShouldBe(broken ? Formats.Format(Formats.PatcherSummary, 0, 1) : "");
        window.Close();
        return Task.CompletedTask;
    });
}
