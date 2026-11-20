// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Projects;

public sealed class RecordKindPickerTests
{
    [Fact]
    public Task ListsTypesByTheirWordsWithSignaturesInAColumnAndTheCommonOnesFirstSetApartByARule() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plate");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project to open").ConfigureAwait(true);
        var window = new Window { Width = 1400, Height = 2000, Content = new ProjectView { DataContext = project } };
        window.Show();
        SearchComboBox? Picker() => window.GetVisualDescendants().OfType<SearchComboBox>().SingleOrDefault(c => AutomationProperties.GetName(c) == Strings.RecordKind);
        await Ui.Until(() => Picker() is not null, "the type picker on screen").ConfigureAwait(true);
        var picker = Picker()!;

        picker.IsDropDownOpen = true;
        await Ui.Until(() => List(picker) is not null && Items(picker).Count > 5, "the types listed").ConfigureAwait(true);

        var items = Items(picker);
        ((RecordKind)items[0].DataContext!).Common.ShouldBeTrue();
        // each signature ends at its row's right edge, rows being one width
        items.Select(i => i.Bounds.Width).Distinct().ShouldHaveSingleItem();
        items.Select(i => (Item: i, Signature: i.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Classes.Contains("secondary"))))
            .Select(p => Math.Round(p.Signature.TranslatePoint(new Point(p.Signature.Bounds.Width, 0), p.Item)!.Value.X))
            .Distinct().ShouldHaveSingleItem();
        var leveled = project.Records!.Kinds.Single(k => k.Name == "LeveledNpc");
        Texts(items.Single(i => ReferenceEquals(i.DataContext, leveled))).ShouldBe(["Leveled NPC", "LVLN"]);
        items.Where(Ruled).Select(i => i.DataContext).ShouldBe([project.Records.Kinds.First(k => !k.Common)]);

        // a search keeps the rule between the common and other types it matches, and draws none when it matches only one sort
        picker.Search = "ing";
        await Ui.Until(() => Shown(picker).SequenceEqual(picker.Matches.Cast<RecordKind>()), "the matches listed").ConfigureAwait(true);
        var matches = picker.Matches.Cast<RecordKind>().ToList();
        matches.ShouldContain(k => k.Common);
        matches.ShouldContain(k => !k.Common);
        Items(picker).Where(Ruled).Select(i => i.DataContext).ShouldBe([matches.First(k => !k.Common)]);
        picker.Search = "acoustic";
        await Ui.Until(() => picker.Matches.Count == 1 && Shown(picker).SequenceEqual(picker.Matches.Cast<RecordKind>()), "the one match listed").ConfigureAwait(true);
        Items(picker).ShouldAllBe(i => !Ruled(i));
        picker.IsDropDownOpen = false;
        window.Close();
        // the project window's own chrome logs some; none may come from the picker
        errors.Logged.ShouldNotContain(e => e.Contains("Matches", StringComparison.Ordinal) || e.Contains("Label", StringComparison.Ordinal) || e.Contains("Signature", StringComparison.Ordinal));
    });

    [Fact]
    public Task KeepsOneWidthWideEnoughForEveryTypeAndClearOfTheScrollBarWhereverItIsScrolled() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plate");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project to open").ConfigureAwait(true);
        var window = new Window { Width = 1400, Height = 900, Content = new ProjectView { DataContext = project } };
        window.Show();
        SearchComboBox? Picker() => window.GetVisualDescendants().OfType<SearchComboBox>().SingleOrDefault(c => AutomationProperties.GetName(c) == Strings.RecordKind);
        await Ui.Until(() => Picker() is not null, "the type picker on screen").ConfigureAwait(true);
        var picker = Picker()!;

        picker.IsDropDownOpen = true;
        await Ui.Until(() => List(picker) is { Bounds.Width: > 0 } && Items(picker).Count == project.Records!.Kinds.Count, "every type laid out").ConfigureAwait(true);
        var list = List(picker)!;
        var bar = list.GetVisualDescendants().OfType<ScrollBar>().Single(b => b.Orientation == Avalonia.Layout.Orientation.Vertical);
        await Ui.Until(() => bar.IsVisible, "the list to scroll").ConfigureAwait(true);
        var width = list.Bounds.Width;

        var scroller = list.GetVisualDescendants().OfType<ScrollViewer>().First();
        scroller.Offset = new Vector(0, scroller.Extent.Height);
        await Ui.Until(() => scroller.Offset.Y > 0 && scroller.Offset.Y + scroller.Viewport.Height >= scroller.Extent.Height - 1,
            "the list scrolled to its end", () => $"offset {scroller.Offset}, viewport {scroller.Viewport}, extent {scroller.Extent}").ConfigureAwait(true);

        list.Bounds.Width.ShouldBe(width);
        var barLeft = bar.TranslatePoint(default, list)!.Value.X;
        var sig0 = Items(picker)[^1].GetVisualDescendants().OfType<TextBlock>().Single(t => t.Classes.Contains("secondary"));
        var sv = list.GetVisualDescendants().OfType<ScrollViewer>().First();
        var pres = list.GetVisualDescendants().OfType<ItemsPresenter>().First();
        true.ShouldBeFalse($"list {list.Bounds} bar {bar.Bounds} barLeft {barLeft} barVis {bar.IsVisible} sigRight {sig0.TranslatePoint(new Point(sig0.Bounds.Width, 0), list)} sv {sv.Bounds} pres {pres.Bounds} presInList {pres.TranslatePoint(default, list)} autoHide {sv.AllowAutoHide} padding {list.Padding} item {Items(picker)[^1].Bounds} itemPad {Items(picker)[^1].Padding}");
        foreach (var item in Items(picker))
        {
            var label = item.GetVisualDescendants().OfType<TextBlock>().Single(t => !t.Classes.Contains("secondary"));
            label.TextLayout.TextLines.ShouldAllBe(l => !l.HasCollapsed, ((RecordKind)item.DataContext!).Label);
            var signature = item.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Classes.Contains("secondary"));
            signature.TranslatePoint(new Point(signature.Bounds.Width, 0), list)!.Value.X.ShouldBeLessThanOrEqualTo(barLeft);
        }
        picker.IsDropDownOpen = false;
        window.Close();
    });

    private static ListBox? List(SearchComboBox picker) =>
        picker.GetVisualDescendants().OfType<Popup>().SingleOrDefault()?.Child?.GetVisualDescendants().OfType<ListBox>().SingleOrDefault();

    private static List<ListBoxItem> Items(SearchComboBox picker) => List(picker) is { } list
        ? [.. list.GetRealizedContainers().OfType<ListBoxItem>().Where(i => i.IsEffectivelyVisible).OrderBy(list.IndexFromContainer)]
        : [];

    // once every row is laid out
    private static IEnumerable<RecordKind> Shown(SearchComboBox picker) =>
        Items(picker) is var items && items.All(i => i.GetVisualDescendants().OfType<Separator>().Any()) ? items.Select(i => (RecordKind)i.DataContext!) : [];

    private static bool Ruled(ListBoxItem item) => item.GetVisualDescendants().OfType<Separator>().Single().IsVisible;

    private static string?[] Texts(ListBoxItem item) => [.. item.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsVisible).Select(t => t.Text)];
}
