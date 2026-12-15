// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class RecipeRunResultWindowTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ShowsEachTypesCountTheClashesAndProblemsAndAnswersWhetherToFlag(bool flag) => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var owner = new Window();
        owner.Show();
        var window = new RecipeRunResultWindow(new RecipeRunResult(
            "Item Sorting", [new RecipeRunCount("Ammunition", 3, 10), new RecipeRunCount("Weapon", 1, 5)], 2,
            ["Top: covered and exposed clash, so neither was applied"], ["Top: meshes/top.nif could not be read"]));

        var answer = window.ShowDialog<bool>(owner);
        await Ui.Until(() => Shown(window).Contains("Ammunition: 3 of 10"), "the result on screen").ConfigureAwait(true);
        Shown(window).ShouldBe(
        [
            "Records changed: 4 of 15", "Ammunition: 3 of 10", "Weapon: 1 of 5", "New records: 2", "Top: covered and exposed clash, so neither was applied",
            "Top: meshes/top.nif could not be read",
        ]);
        Visible(window).ShouldNotContain(Strings.RunResultUnchanged);
        var pressed = flag ? Strings.SuggestionClashesFlag : Strings.ExportClose;
        window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, pressed)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        (await answer.ConfigureAwait(true)).ShouldBe(flag);
        owner.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task ARunThatChangedNothingSaysSoAndOffersNoFlag() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var owner = new Window();
        owner.Show();
        var window = new RecipeRunResultWindow(new RecipeRunResult("Item Sorting", [new RecipeRunCount("Ammunition", 0, 393)], 0, [], []));

        var answer = window.ShowDialog<bool>(owner);
        await Ui.Until(() => Visible(window).Contains(Strings.RunResultUnchanged), "the result on screen").ConfigureAwait(true);
        Shown(window).ShouldBe(["Records changed: 0 of 393"]);
        window.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible).Select(b => b.Content).ShouldBe([Strings.ExportClose]);
        window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, Strings.ExportClose)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        (await answer.ConfigureAwait(true)).ShouldBeFalse();
        owner.Close();
        errors.Logged.ShouldBeEmpty();
    });

    // the selectable lines on screen, in order
    private static List<string?> Shown(Window window) =>
        [.. window.GetVisualDescendants().OfType<SelectableTextBlock>().Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text)).Select(t => t.Text)];

    private static List<string?> Visible(Window window) => [.. window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text)];
}
