// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using PatchStudio.Contract.Layout;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

public sealed class TraitHeadingsTests
{
    [Fact]
    public Task APatchersTitleOutranksItsCategoriesAndACategoryOutranksTheCheckboxGroupsInIt() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var patcher = new FakePatcher(
            "Straps",
            [new FakeTrait("a", _ => []), new FakeTrait("b", _ => []), new FakeTrait("c", _ => [])],
            layout: new TraitSection(null, [new TraitSection("Body", [new TraitCheckboxes("Harness", ["a"]), new TraitCheckboxes(null, ["b"])]), new TraitCheckboxes("Extras", ["c"])]));
        using var panel = await TraitsWindow.Show(patcher).ConfigureAwait(true);
        await Ui.Until(() => Text(panel.Window, "Extras") is { IsEffectivelyVisible: true }, "the layout on screen").ConfigureAwait(true);

        var title = Text(panel.Window, "Straps")!;
        var body = Text(panel.Window, "Body")!;
        var harness = Text(panel.Window, "Harness")!;
        var extras = Text(panel.Window, "Extras")!;
        (title.FontSize, title.FontWeight, title.Opacity).ShouldBe((15, FontWeight.SemiBold, 1));
        title.Foreground.ShouldNotBe(body.Foreground);
        var rule = title.GetVisualAncestors().OfType<Border>().First(b => b.Classes.Contains("title"));
        (rule.BorderThickness.Bottom, rule.Margin.Top).ShouldBe((1, 12));
        foreach (var category in new[] { body, extras })
        {
            (category.FontSize, category.FontWeight, category.Opacity, category.Margin.Top, category.Margin.Bottom).ShouldBe((13, FontWeight.SemiBold, 1, 8, 2));
        }
        (harness.FontSize, harness.FontWeight).ShouldBe((11, FontWeight.SemiBold));
        panel.Window.TryFindResource("TextHint", panel.Window.ActualThemeVariant, out var hint).ShouldBeTrue();
        harness.Foreground.ShouldBeSameAs(hint);
        errors.Logged.ShouldBeEmpty();
    });

    private static TextBlock? Text(Window window, string text) =>
        window.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == text);
}
