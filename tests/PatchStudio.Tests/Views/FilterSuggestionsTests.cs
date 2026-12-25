// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>The filters suggested under the record list's search, by typing into it as the user does.</summary>
public sealed class FilterSuggestionsTests
{
    private static readonly string[] Marks = ["HeavyA", "HeavyB", "HeavyC", "HeavyD", "HeavyE", "HeavyF"];

    [Fact]
    public Task TypingSuggestsFiltersAndTheArrowsAndEnterAddOneInPlaceOfTheSearch() => Headless.Run(async () =>
    {
        using var game = Heavy();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, view) = await Shown(project).ConfigureAwait(true);
        var suggestions = records.Suggestions;

        window.KeyTextInput("h");
        suggestions.IsOpen.ShouldBeFalse();
        window.KeyTextInput("eavy");
        await Ui.Until(() => Titles(suggestions).Contains(Strings.ChipKeyword), "the keywords read", () => string.Join(", ", Titles(suggestions))).ConfigureAwait(true);

        // quick kinds first, the costly after, each with its first few and how many more
        Titles(suggestions).ShouldBe([Strings.ChipPlugin, Strings.ChipKeyword]);
        ((SuggestedText)suggestions.Rows[0]).Text.ShouldBe(Formats.Format(Formats.SuggestText, "heavy"));
        Labels(suggestions).ShouldBe(["HeavyArmory.esp", "HeavyA", "HeavyB", "HeavyC", "HeavyD"]);
        view.FindControl<Popup>("Suggestions")!.IsOpen.ShouldBeTrue();

        // Down to the text, the plugin, then the first keyword
        for (var i = 0; i < 3; i++)
        {
            Press(window, Key.Down);
        }
        suggestions.Highlighted.ShouldBeOfType<FacetValue>().Label.ShouldBe("HeavyA");
        Press(window, Key.Up);
        Press(window, Key.Down);
        Press(window, Key.Enter);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Has Keyword: HeavyA");
        (records.Search, suggestions.IsOpen, view.FindControl<TextBox>("Search")!.IsFocused).ShouldBe(("", false, true));
        await Chips.Shows(project, "those with the keyword", "Armor 1", "Armor 2").ConfigureAwait(true);

        // nothing more is read once it is closed
        records.Filters.Wanted.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task TheCostlyKindsComeInBelowWithoutMovingTheRest() => Headless.Run(async () =>
    {
        using var game = Heavy();
        using var held = new ManualResetEventSlim();
        var holding = false;
        var patcher = new FakePatcher("p", [new FakeTrait("slow", _ => [], applies: _ => !Volatile.Read(ref holding) || held.Wait(TimeSpan.FromSeconds(20)))]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        var (records, window, _) = await Shown(project).ConfigureAwait(true);
        var suggestions = records.Suggestions;
        Volatile.Write(ref holding, true);

        window.KeyTextInput("heavy");
        await Ui.Until(() => suggestions.IsOpen, "the quick kinds").ConfigureAwait(true);
        Titles(suggestions).ShouldBe([Strings.ChipPlugin]);
        _ = suggestions.Rows[^1].ShouldBeOfType<SuggestedNote>();
        List<object> before = [.. suggestions.Rows.SkipLast(1)];
        Press(window, Key.Down);
        Press(window, Key.Down);
        var highlighted = suggestions.Highlighted.ShouldBeOfType<FacetValue>();

        held.Set();
        await Ui.Until(() => Titles(suggestions).Contains(Strings.ChipKeyword), "the keywords read").ConfigureAwait(true);
        suggestions.Rows.Take(before.Count).ShouldBe(before);
        suggestions.Highlighted.ShouldBeSameAs(highlighted);
        window.Close();
    });

    [Fact]
    public Task ClickingAMarkExcludesARowIncludesAndShowMoreShowsTheRest() => Headless.Run(async () =>
    {
        using var game = Heavy();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, view) = await Shown(project).ConfigureAwait(true);
        var suggestions = records.Suggestions;
        var list = ((SuggestionsView)view.FindControl<Popup>("Suggestions")!.Child!).FindControl<ListBox>("Suggested")!;

        window.KeyTextInput("heavy");
        await Ui.Until(() => suggestions.Rows.OfType<SuggestedMore>().Any(), "more keywords").ConfigureAwait(true);
        Click(await Row(list, suggestions.Rows.OfType<SuggestedMore>().Single()).ConfigureAwait(true));
        Labels(suggestions).ShouldBe(["HeavyArmory.esp", .. Marks]);
        suggestions.Rows.OfType<SuggestedMore>().ShouldBeEmpty();

        var row = await Row(list, Value(suggestions, "HeavyB")).ConfigureAwait(true);
        var exclude = row.GetVisualDescendants().OfType<ToggleButton>().Single(b => b.Name == "Exclude");
        ((IToggleProvider)ControlAutomationPeer.CreatePeerForElement(exclude)).Toggle();
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Lacks Keyword: HeavyB");
        (records.Search, suggestions.IsOpen).ShouldBe(("", false));

        window.KeyTextInput("heavya");
        await Ui.Until(() => Titles(suggestions).Contains(Strings.ChipKeyword), "the keywords again").ConfigureAwait(true);
        Click(await Row(list, Value(suggestions, "HeavyA")).ConfigureAwait(true));
        records.Filters.Chips.Select(c => c.Text).ShouldBe(["Lacks Keyword: HeavyB", "Has Keyword: HeavyA"]);
        view.FindControl<TextBox>("Search")!.IsFocused.ShouldBeTrue();
        window.Close();
    });

    [Fact]
    public Task AKindTypedSuggestsItsValuesAloneAndExcludesWhenTypedTo() => Headless.Run(async () =>
    {
        using var game = Heavy();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, _) = await Shown(project).ConfigureAwait(true);
        var suggestions = records.Suggestions;

        window.KeyTextInput("-kw:");
        await Ui.Until(() => Labels(suggestions).Count == FilterSuggestions.Shown, "the first keywords").ConfigureAwait(true);
        Titles(suggestions).ShouldBe([Strings.ChipKeyword]);
        suggestions.Rows.OfType<SuggestedText>().ShouldBeEmpty();
        window.KeyTextInput("heavyc");
        Labels(suggestions).ShouldBe(["HeavyC"]);
        Press(window, Key.Down);
        Press(window, Key.Enter);

        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Lacks Keyword: HeavyC");
        window.Close();
    });

    [Fact]
    public Task EscapeOrEnterLeavesTheTextAsASearchAndTypingSuggestsAgain() => Headless.Run(async () =>
    {
        using var game = Heavy();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window, _) = await Shown(project).ConfigureAwait(true);
        var suggestions = records.Suggestions;

        window.KeyTextInput("heavy");
        await Ui.Until(() => suggestions.IsOpen, "suggestions").ConfigureAwait(true);
        Press(window, Key.Escape);
        (suggestions.IsOpen, records.Search).ShouldBe((false, "heavy"));
        window.KeyTextInput("a");
        await Ui.Until(() => suggestions.IsOpen, "suggestions again").ConfigureAwait(true);
        Press(window, Key.Enter);
        (suggestions.IsOpen, records.Search, records.Filters.Chips.Count).ShouldBe((false, "heavya", 0));

        // text that names no filter, and text put there other than by typing, suggest nothing
        window.KeyTextInput("zz");
        await Ui.Until(() => !records.Filters.Flyout.Sections.Any(s => s.Pending), "every kind read").ConfigureAwait(true);
        suggestions.IsOpen.ShouldBeFalse();
        records.Search = "";
        suggestions.Focused = false;
        records.Search = "heavy";
        (suggestions.IsOpen, records.Filters.Wanted).ShouldBe((false, false));
        window.Close();
    });

    // HeavyA on the first two armors, the rest of the marks on the first
    private static SkyrimMo2 Heavy()
    {
        var game = new SkyrimMo2(Marks);
        var armory = game.Mod("HeavyArmory");
        for (var i = 1; i <= 3; i++)
        {
            var armor = armory.Armors.AddNew($"Armor{i}");
            armor.Name = $"Armor {i}";
            armor.Keywords = [.. Marks.Take(i == 1 ? Marks.Length : i == 2 ? 1 : 0).Select(n => game.Keyword(n).ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>())];
        }
        return game;
    }

    // the list with the cursor in its search
    private static async Task<(RecordListViewModel Records, Window Window, RecordListView View)> Shown(ProjectViewModel project)
    {
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var view = new RecordListView { DataContext = project.Records };
        var window = new Window { Width = 1200, Height = 700, Content = view };
        window.Show();
        await Ui.Until(() => project.Records!.Filters.Offers.Count > 0, "the quick kinds offered").ConfigureAwait(true);
        view.FindControl<TextBox>("Search")!.Focus().ShouldBeTrue();
        return (project.Records!, window, view);
    }

    private static List<string> Titles(FilterSuggestions suggestions) => [.. suggestions.Rows.OfType<FacetHeading>().Select(h => h.Title)];

    private static List<string> Labels(FilterSuggestions suggestions) => [.. suggestions.Rows.OfType<FacetValue>().Select(v => v.Label)];

    private static FacetValue Value(FilterSuggestions suggestions, string label) => suggestions.Rows.OfType<FacetValue>().Single(v => v.Label == label);

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
    }

    private static async Task<Control> Row(ListBox list, object item)
    {
        await Ui.Until(() => list.ContainerFromItem(item) is { Bounds.Height: > 0 }, "the row shown").ConfigureAwait(true);
        return list.ContainerFromItem(item)!;
    }

    // a real press and release near its left end, clear of the marks
    private static void Click(Control row)
    {
        var top = TopLevel.GetTopLevel(row)!;
        var at = row.TranslatePoint(new Point(20, row.Bounds.Height / 2), top)!.Value;
        top.MouseDown(at, MouseButton.Left);
        top.MouseUp(at, MouseButton.Left);
    }
}
