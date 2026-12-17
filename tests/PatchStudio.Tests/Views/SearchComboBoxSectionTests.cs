// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using PatchStudio.Views.Controls;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class SearchComboBoxSectionTests
{
    private static readonly Tag[] Tags = [new("None", null), new("Rifle", "Guns"), new("Fire", "Guns"), new("Fire", "Symbols"), new("Water", "Symbols")];

    [Fact]
    public Task HeadingsStandOverEachSectionAndASearchFindsATagByItsSection() => Headless.Run(() =>
    {
        var (window, combo) = Show();

        Listed(combo).ShouldBe(["None", "# Guns", "Rifle", "Fire", "# Symbols", "Fire", "Water"]);
        combo.Search = "fire";
        Listed(combo).ShouldBe(["# Guns", "Fire", "# Symbols", "Fire"]);
        combo.Search = "symb";
        Listed(combo).ShouldBe(["# Symbols", "Fire", "Water"]);
        combo.Search = "plasma";
        Listed(combo).ShouldBeEmpty();
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheArrowKeysStepOverHeadingsAndEnterPicksTheTagOfThatSection() => Headless.Run(async () =>
    {
        var (window, combo) = Show();
        combo.Search = "fire";
        await Ui.Until(() => List(window)?.SelectedItem is Tag, "the first match highlighted").ConfigureAwait(true);
        List(window)!.SelectedItem.ShouldBeSameAs(Tags[2]);

        Press(window, Key.Up);
        List(window)!.SelectedItem.ShouldBeSameAs(Tags[2]);
        Press(window, Key.Down);
        List(window)!.SelectedItem.ShouldBeSameAs(Tags[3]);
        Press(window, Key.Enter);

        combo.SelectedItem.ShouldBeSameAs(Tags[3]);
        combo.IsDropDownOpen.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task AHeadingIsToldApartFromATagAndPressingItPicksNothing() => Headless.Run(async () =>
    {
        var (window, combo) = Show();
        await Ui.Until(() => Rows(window).Count == 7, "the rows", () => $"{Rows(window).Count}").ConfigureAwait(true);

        Rows(window).Select(r => (r.IsEnabled, AutomationProperties.GetHeadingLevel(r))).ShouldBe([(true, 0), (false, 1), (true, 0), (true, 0), (false, 1), (true, 0), (true, 0)]);
        Click(Rows(window)[4]);
        (combo.IsDropDownOpen, combo.SelectedItem).ShouldBe((true, null));
        Click(Rows(window)[6]);
        (combo.IsDropDownOpen, combo.SelectedItem).ShouldBe((false, Tags[4]));
        window.Close();
    });

    private static (Window Window, SearchComboBox Combo) Show()
    {
        var combo = new SearchComboBox
        {
            ItemsSource = Tags,
            ItemTemplate = new FuncDataTemplate<Tag>((t, _) => new TextBlock { Text = t?.Name }),
            SectionBinding = new Binding(nameof(Tag.Section)),
        };
        TextSearch.SetTextBinding(combo, new Binding(nameof(Tag.Name)));
        var window = new Window { Width = 400, Height = 600, Content = combo };
        window.Show();
        combo.IsDropDownOpen = true;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        return (window, combo);
    }

    private static IEnumerable<string> Listed(SearchComboBox combo) => combo.Matches.Select(m => m is SearchSection heading ? "# " + heading.Name : ((Tag)m).Name);

    private static ListBox? List(Window window) =>
        window.GetVisualDescendants().OfType<SearchComboBox>().Single().GetTemplateDescendants().OfType<Popup>().Single().Child?.GetVisualDescendants().OfType<ListBox>().FirstOrDefault();

    private static List<ListBoxItem> Rows(Window window) =>
        List(window) is { } list ? [.. list.GetRealizedContainers().OfType<ListBoxItem>().OrderBy(list.IndexFromContainer)] : [];

    private static void Press(Window window, Key key)
    {
        var box = window.GetVisualDescendants().OfType<SearchComboBox>().Single().GetTemplateDescendants().OfType<Popup>().Single().Child!.GetVisualDescendants().OfType<TextBox>().First();
        box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, Source = box });
    }

    private static void Click(ListBoxItem row)
    {
        var top = TopLevel.GetTopLevel(row)!;
        var at = row.TranslatePoint(new(row.Bounds.Width / 2, row.Bounds.Height / 2), top)!.Value;
        top.MouseDown(at, MouseButton.Left);
        top.MouseUp(at, MouseButton.Left);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    private sealed record Tag(string Name, string? Section);
}
