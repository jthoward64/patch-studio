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
        items.ShouldAllBe(i => !Ruled(i));
        var leveled = project.Records!.Kinds.Single(k => k.Name == "LeveledNpc");
        Texts(items.Single(i => ReferenceEquals(i.DataContext, leveled))).ShouldBe(["Leveled NPC", "LVLN"]);

        var uncommon = project.Records.Kinds.First(k => !k.Common);
        List(picker)!.ScrollIntoView(uncommon);
        await Ui.Until(() => Items(picker).Any(i => ReferenceEquals(i.DataContext, uncommon)), "the first other type listed").ConfigureAwait(true);
        Items(picker).Where(Ruled).Select(i => i.DataContext).ShouldBe([uncommon]);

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

    private static ListBox? List(SearchComboBox picker) =>
        picker.GetVisualDescendants().OfType<Popup>().SingleOrDefault()?.Child?.GetVisualDescendants().OfType<ListBox>().SingleOrDefault();

    private static List<ListBoxItem> Items(SearchComboBox picker) => List(picker) is { } list
        ? [.. list.GetRealizedContainers().OfType<ListBoxItem>().Where(i => i.IsEffectivelyVisible).OrderBy(list.IndexFromContainer)]
        : [];

    private static IEnumerable<RecordKind> Shown(SearchComboBox picker) => Items(picker).Select(i => (RecordKind)i.DataContext!);

    private static bool Ruled(ListBoxItem item) => item.GetVisualDescendants().OfType<Separator>().Single().IsVisible;

    private static string?[] Texts(ListBoxItem item) => [.. item.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsVisible).Select(t => t.Text)];
}
