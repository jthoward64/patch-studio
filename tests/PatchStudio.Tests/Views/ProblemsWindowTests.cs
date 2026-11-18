// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ProblemsWindowTests
{
    [Fact]
    public Task ListsEachProblemWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var window = new ProblemsWindow(["Armory.esp: a Trait is gone", "Recipe X is gone"]);

        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<SelectableTextBlock>().Count() == 2, "both problems listed").ConfigureAwait(true);

        window.GetVisualDescendants().OfType<SelectableTextBlock>().Select(t => t.Text).ShouldBe(["Armory.esp: a Trait is gone", "Recipe X is gone"]);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });
}
