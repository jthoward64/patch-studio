// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.VisualTree;
using PatchStudio.Contract.Layout;
using PatchStudio.Tests.Traits;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Chips flowing in lines with the box adding more taking the rest of the last, drawn as one field.</summary>
public sealed class TokenFieldTests
{
    [Fact]
    public Task ChipsFlowAndTheAdderTakesTheRestOfTheLastLineOrALineOfItsOwn() => Headless.Run(() =>
    {
        var (field, adder, _) = Laid(300, ["a", "b", "c"]);

        Chips(field).Select(Slot).ShouldBe([new Rect(0, 0, 100, 20), new Rect(100, 0, 100, 20), new Rect(200, 0, 100, 20)]);
        Slot(adder).ShouldBe(new Rect(0, 20, 300, 24));

        var (_, roomy, _) = Laid(420, ["a", "b"]);
        Slot(roomy).ShouldBe(new Rect(200, 0, 220, 24));
        return Task.CompletedTask;
    });

    [Fact]
    public Task ChipsComingAndGoingLeaveTheAdderInPlaceAndFocused() => Headless.Run(() =>
    {
        var (field, adder, items) = Laid(600, ["a", "b"]);
        adder.Focus();

        items.Add("c");
        items.RemoveAt(0);
        field.UpdateLayout();

        field.Children[^1].ShouldBeSameAs(adder);
        Chips(field).Select(p => p.Content).ShouldBe(["b", "c"]);
        adder.IsFocused.ShouldBeTrue();
        return Task.CompletedTask;
    });

    [Fact]
    public Task AChipListIsOneFieldOfItsChipsThenAnInlineAdder() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var names = Enumerable.Range(0, 9).Select(i => $"k{i}").ToList();
        var patcher = new FakePatcher("Mods", [.. names.Select(n => new FakeTrait(n, _ => [], present: _ => n is "k0" or "k1"))],
            layout: new TraitSection(null, [new TraitList("Mods", names)], Card: true));
        using var panel = await TraitsWindow.Show(patcher).ConfigureAwait(true);
        TokenField? List() => panel.Window.GetVisualDescendants().OfType<TokenField>().SingleOrDefault(f => f.DataContext is ViewModels.Traits.Layout.TraitListViewModel);
        await Ui.Until(() => List() is { } list && Chips(list).Count == 2, "the two chips").ConfigureAwait(true);

        var field = List()!;
        field.Parent.ShouldBeOfType<Border>().Classes.ShouldContain("tokens");
        var adder = field.Children[^1].ShouldBeOfType<SearchComboBox>();
        adder.Classes.ShouldContain("inline");
        adder.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "AddGlyph").IsEffectivelyVisible.ShouldBeTrue();
        adder.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "DropDownGlyph").IsEffectivelyVisible.ShouldBeFalse();
        // the adder fills the rest of its line
        adder.Bounds.Right.ShouldBe(field.Bounds.Width, 0.5);
        adder.Bounds.Width.ShouldBeGreaterThan(adder.MinWidth);
        errors.Logged.ShouldBeEmpty();
    });

    private static Rect Slot(Control child) => LayoutInformation.GetPreviousArrangeBounds(child) ?? default;

    private static List<ContentPresenter> Chips(TokenField field) => [.. field.Children.OfType<ContentPresenter>()];

    private static (TokenField Field, Border Adder, ObservableCollection<string> Items) Laid(double width, string[] chips)
    {
        var items = new ObservableCollection<string>(chips);
        var adder = new Border { MinWidth = 120, Height = 24, Focusable = true };
        var field = new TokenField
        {
            ItemsSource = items,
            ItemTemplate = new FuncDataTemplate<string>((_, _) => new Border { Width = 100, Height = 20 }),
            Adder = adder,
        };
        var window = new Window { Width = width, Height = 200, Content = new StackPanel { Children = { field } } };
        window.Show();
        window.UpdateLayout();
        return (field, adder, items);
    }
}
