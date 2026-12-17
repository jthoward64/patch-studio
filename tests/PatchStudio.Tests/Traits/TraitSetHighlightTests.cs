// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using PatchStudio.Contract.Layout;
using PatchStudio.ViewModels.Traits.Layout;
using PatchStudio.Views.Controls;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

/// <summary>Traits the records have something other than none for stand out in bold accent text, tinted where the project set them.</summary>
public sealed class TraitSetHighlightTests
{
    private static readonly FakePatcher Patcher = new(
        "Cuts",
        [
            new FakeTrait("Strapped", _ => [], present: _ => true), new FakeTrait("Buckled", _ => [], present: _ => true), new FakeTrait("Laced", _ => []),
            new FakeTrait("Tight", _ => [], exclusiveGroup: "fit", present: _ => true), new FakeTrait("Loose", _ => [], exclusiveGroup: "fit"),
            new FakeTrait("Long", _ => [], exclusiveGroup: "length", present: _ => true), new FakeTrait("Short", _ => [], exclusiveGroup: "length"),
            new FakeTrait("High", _ => [], exclusiveGroup: "collar", present: _ => true), new FakeTrait("Low", _ => [], exclusiveGroup: "collar"),
            new FakeTrait("Split", _ => [], exclusiveGroup: "hem"), new FakeTrait("Plain", _ => [], exclusiveGroup: "hem"),
            new FakeTrait("Full", _ => [], exclusiveGroup: "sleeve"), new FakeTrait("Cap", _ => [], exclusiveGroup: "sleeve"),
            new FakeTrait("Bare", _ => [], exclusiveGroup: "sleeve", present: _ => true),
            new FakeTrait("S1", _ => [], present: _ => true), new FakeTrait("S1#2", _ => []), new FakeTrait("P1", _ => []), new FakeTrait("P1#2", _ => []),
        ],
        layout: new TraitSection(null, [
            new TraitCheckboxes("Straps", ["Strapped", "Buckled", "Laced"]),
            new TraitRadios("Fit", ["Tight", "Loose"]),
            new TraitSelect("Length", ["Long", "Short"]),
            new TraitSelect("Collar", ["High", "Low"]),
            new TraitSelect("Hem", ["Split", "Plain"]),
            new TraitSelect("Sleeve", ["Full", "Cap"]),
            new TraitPair(new TraitSelect("Outer", ["S1", "P1"]), new TraitSelect("Inner", ["S1#2", "P1#2"]), [new SlotOption("S1", "S1#2"), new SlotOption("P1", "P1#2")]),
        ]));

    // the Hem card's second select has no name but follows a named one
    private static readonly FakePatcher Carded = new(
        "Cards",
        [
            new FakeTrait("Long", _ => [], exclusiveGroup: "length"), new FakeTrait("Short", _ => [], exclusiveGroup: "length"),
            new FakeTrait("High", _ => [], exclusiveGroup: "collar", present: _ => true), new FakeTrait("Low", _ => [], exclusiveGroup: "collar"),
            new FakeTrait("Wide", _ => [], exclusiveGroup: "flare"), new FakeTrait("Slim", _ => [], exclusiveGroup: "flare"),
            new FakeTrait("Boxy", _ => [], exclusiveGroup: "cut"), new FakeTrait("Fitted", _ => [], exclusiveGroup: "cut"),
            new FakeTrait("Split", _ => [], exclusiveGroup: "hem"), new FakeTrait("Plain", _ => [], exclusiveGroup: "hem"),
            new FakeTrait("Full", _ => [], exclusiveGroup: "sleeve"), new FakeTrait("Cap", _ => [], exclusiveGroup: "sleeve"),
        ],
        layout: new TraitSection(null, [
            new TraitSection("Length", [new TraitSelect(null, ["Long", "Short"])], Card: true),
            new TraitSection("Collar", [new TraitSelect(null, ["High", "Low"])], Card: true),
            new TraitSection("Hem", [new TraitSelect(null, ["Wide", "Slim"]), new TraitSelect("Cut", ["Boxy", "Fitted"]), new TraitSelect(null, ["Split", "Plain"])], Card: true),
            new TraitSection("Sleeves", [new TraitSelect("Sleeve", ["Full", "Cap"])], Card: true),
        ]));

    private static readonly string[] Applied = ["Cuts:Buckled", "Cuts:Long", "Cuts:S1"];

    private enum Look
    {
        Plain,
        Set,
        Own,
    }

    [Fact]
    public Task TraitsTheRecordsHaveAreBoldAccentTextAndThoseTheProjectSetAreTinted() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var panel = await TraitsWindow.Show([Patcher], applied: Applied).ConfigureAwait(true);
        var window = panel.Window;
        await Ui.Until(() => window.GetVisualDescendants().OfType<FieldRow>().Any(r => r.Label == "Inner" && r.IsEffectivelyVisible), "the layout on screen").ConfigureAwait(true);

        Shows(Text(window, "Strapped")!, Look.Set);
        Shows(Text(window, "Buckled")!, Look.Own);
        Shows(Text(window, "Laced")!, Look.Plain);
        Shows(Text(window, "Tight")!, Look.Set);
        Shows(Text(window, "Loose")!, Look.Plain);
        Shows(Label(window, "Length"), Look.Own);
        Shows(Label(window, "Collar"), Look.Set);
        Shows(Label(window, "Hem"), Look.Plain);
        Dropdown(window, "Sleeve").Selected!.IsEnabled.ShouldBeFalse();
        Shows(Label(window, "Sleeve"), Look.Set);
        Shows(Label(window, "Outer"), Look.Own);
        Shows(Label(window, "Inner"), Look.Plain);
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task ATintedLabelStillLeavesItsFieldInTheSharedColumn() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var panel = await TraitsWindow.Show([Patcher], applied: Applied).ConfigureAwait(true);
        var window = panel.Window;
        await Ui.Until(() => window.GetVisualDescendants().OfType<FieldRow>().Any(r => r.Label == "Hem" && r.IsEffectivelyVisible), "the layout on screen").ConfigureAwait(true);

        Left(window, Field(Row(window, "Length"))).ShouldBe(Left(window, Field(Row(window, "Hem"))), 0.5);
        Left(window, Label(window, "Length")).ShouldBe(Left(window, Label(window, "Hem")) - 3, 0.5);
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task PickingAValueMarksItsLabelAsTheProjectsAtOnce() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var panel = await TraitsWindow.Show(Patcher).ConfigureAwait(true);
        var window = panel.Window;
        await Ui.Until(() => window.GetVisualDescendants().OfType<FieldRow>().Any(r => r.Label == "Hem" && r.IsEffectivelyVisible), "the layout on screen").ConfigureAwait(true);
        Shows(Label(window, "Hem"), Look.Plain);

        var hem = Dropdown(window, "Hem");
        hem.Selected = hem.Options.Single(o => o.Label == "Split");

        await Ui.Until(() => Label(window, "Hem").FontWeight == FontWeight.SemiBold, "the label marked").ConfigureAwait(true);
        Shows(Label(window, "Hem"), Look.Own);
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task ACardsTitleIsMarkedForTheUnnamedDropdownsItNames() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var panel = await TraitsWindow.Show([Carded], applied: ["Cards:Long", "Cards:Split", "Cards:Full"]).ConfigureAwait(true);
        var window = panel.Window;
        await Ui.Until(() => Text(window, "Sleeves") is { IsEffectivelyVisible: true }, "the cards on screen").ConfigureAwait(true);

        Shows(Title(window, "Length"), Look.Own);
        Shows(Title(window, "Collar"), Look.Set);
        Shows(Title(window, "Hem"), Look.Plain);
        Shows(Label(window, "Cut"), Look.Plain);
        Shows(Title(window, "Sleeves"), Look.Plain);
        Shows(Label(window, "Sleeve"), Look.Own);
        Unlabelled(window).Count.ShouldBe(4);
        Unlabelled(window).ShouldAllBe(l => l.Background == null);
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task PickingInAnUnnamedDropdownMarksItsCardsTitleAtOnce() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var panel = await TraitsWindow.Show(Carded).ConfigureAwait(true);
        var window = panel.Window;
        await Ui.Until(() => Text(window, "Length") is { IsEffectivelyVisible: true }, "the cards on screen").ConfigureAwait(true);
        Shows(Title(window, "Length"), Look.Plain);

        var card = (TraitCardViewModel)Title(window, "Length").DataContext!;
        var length = ((TraitSelectViewModel)card.Children.Single()).Dropdown;
        length.Selected = length.Options.Single(o => o.Label == "Long");
        await Ui.Until(() => Title(window, "Length").Classes.Contains("own"), "the title marked").ConfigureAwait(true);
        Shows(Title(window, "Length"), Look.Own);

        length.Selected = length.Options.Single(o => o.IsNone);
        await Ui.Until(() => !Title(window, "Length").Classes.Contains("set"), "the title plain again").ConfigureAwait(true);
        Shows(Title(window, "Length"), Look.Plain);
        errors.Logged.ShouldBeEmpty();
    });

    private static void Shows(TextBlock text, Look look)
    {
        var window = (Window)TopLevel.GetTopLevel(text)!;
        window.TryFindResource("TextAccent", window.ActualThemeVariant, out var accent).ShouldBeTrue();
        window.TryFindResource("RowEdited", window.ActualThemeVariant, out var edited).ShouldBeTrue();
        (text.Foreground == accent).ShouldBe(look != Look.Plain, text.Text);
        if (!text.Classes.Contains("subheader") && !text.Classes.Contains("cardtitle"))
        {
            text.FontWeight.ShouldBe(look == Look.Plain ? FontWeight.Normal : FontWeight.SemiBold, text.Text);
        }
        (text.Background == edited).ShouldBe(look == Look.Own, text.Text);
    }

    private static TextBlock? Text(Window window, string text) =>
        window.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == text && t.Name != "PART_Label");

    private static TextBlock Title(Window window, string text) =>
        window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == text && t.Classes.Contains("cardtitle"));

    private static List<TextBlock> Unlabelled(Window window) =>
        [.. window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Name == "PART_Label" && string.IsNullOrEmpty(t.Text) && t.FindAncestorOfType<FieldRow>()!.DataContext is TraitSelectViewModel)];

    private static FieldRow Row(Window window, string label) =>
        window.GetVisualDescendants().OfType<FieldRow>().Single(r => r.Label == label && r.IsEffectivelyVisible);

    private static TextBlock Label(Window window, string label) =>
        Row(window, label).GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_Label");

    private static Avalonia.Controls.Presenters.ContentPresenter Field(FieldRow row) =>
        row.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().First(p => p.Name == "PART_ContentPresenter");

    private static TraitDropdownViewModel Dropdown(Window window, string label) => ((TraitSelectViewModel)Row(window, label).DataContext!).Dropdown;

    private static double Left(Window window, Visual control) => control.TranslatePoint(default, window)!.Value.X;
}
