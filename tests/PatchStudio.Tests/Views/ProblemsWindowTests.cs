// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ProblemsWindowTests
{
    [Fact]
    public Task ListsEachProblemWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var window = new ProblemsWindow(new FakeProblems("Armory.esp: a Trait is gone", "Recipe X is gone"));

        window.Show();
        await Ui.Until(() => Shown(window).Count == 2, "both problems listed").ConfigureAwait(true);

        Shown(window).ShouldBe(["Armory.esp: a Trait is gone", "Recipe X is gone"]);
        Buttons(window).ShouldBe([Strings.ExportClose]);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    private static List<string?> Shown(Window window) =>
        [.. window.GetVisualDescendants().OfType<SelectableTextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text)];

    private static List<object?> Buttons(Window window) => [.. window.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible).Select(b => b.Content)];
}
