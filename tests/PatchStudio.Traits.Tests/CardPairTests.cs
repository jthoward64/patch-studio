// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using PatchStudio.Contract.Layout;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

/// <summary>Cards the layout pairs sit side by side in a wide panel and one under the other in a narrow one.</summary>
public sealed class CardPairTests
{
    private static readonly FakePatcher Patcher = new(
        "Outfits",
        [new FakeTrait("Bra", _ => []), new FakeTrait("Panty", _ => []), new FakeTrait("Cape", _ => [])],
        layout: new TraitSection(null,
        [
            new TraitSection("Body",
            [
                new TraitSection("Top", [new TraitCheckboxes(null, ["Bra"])], Card: true, SharesRowWithNext: true),
                new TraitSection("Bottom", [new TraitCheckboxes(null, ["Panty"])], Card: true),
                new TraitSection("Other", [new TraitCheckboxes(null, ["Cape"])], Card: true),
            ]),
        ]));

    [Fact]
    public Task InAWidePanelAPairedCardSitsBesideTheNextAndTheOthersSpanIt() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var panel = await TraitsWindow.Show(Patcher, width: 800).ConfigureAwait(true);
        await Ui.Until(() => Card(panel.Window, "Other") is { IsEffectivelyVisible: true }, "the cards on screen").ConfigureAwait(true);

        var (top, bottom, other) = (At(panel.Window, "Top"), At(panel.Window, "Bottom"), At(panel.Window, "Other"));
        bottom.Y.ShouldBe(top.Y, 0.5);
        bottom.X.ShouldBeGreaterThan(top.Right);
        bottom.Height.ShouldBe(top.Height, 0.5);
        other.Y.ShouldBeGreaterThan(top.Bottom);
        other.Width.ShouldBe(bottom.Right - top.X, 0.5);
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task InANarrowPanelAPairGoesOneUnderTheOther() => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show(Patcher, width: 500).ConfigureAwait(true);
        await Ui.Until(() => Card(panel.Window, "Other") is { IsEffectivelyVisible: true }, "the cards on screen").ConfigureAwait(true);

        var (top, bottom) = (At(panel.Window, "Top"), At(panel.Window, "Bottom"));
        bottom.Y.ShouldBeGreaterThan(top.Bottom);
        bottom.Width.ShouldBe(top.Width, 0.5);
    });

    private static Border? Card(Window window, string title) =>
        window.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(t => AutomationProperties.GetName(t) == title)
            ?.GetVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("card"));

    private static Rect At(Window window, string title)
    {
        var card = Card(window, title)!;
        return new Rect(card.TranslatePoint(default, window)!.Value, card.Bounds.Size);
    }
}
