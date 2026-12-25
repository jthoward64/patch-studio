// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class RecordListFilterTests
{
    private static readonly string[] SlotNames = ["32 Body", "33 Hands", "37 Feet", "Head"];

    [Fact]
    public Task ClickingAValueInTheFiltersFlyoutIncludesThenExcludesThenClearsItAndTheChipsAndTheFlyoutStayInStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        game.Mod("Wardrobe").Armors.AddNew("Boots").Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var records = project.Records!;
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        var button = view.FindControl<Button>("FiltersButton")!;
        var chips = ChipsOf(view);
        window.Show();
        await Ui.Until(() => Chips.Offer(records, FilterKinds.Plugin, "Wardrobe.esp") is not null, "the plugins offered").ConfigureAwait(true);
        button.Content.ShouldBe(Strings.RecordsFilters);
        var flyout = Open(button);
        var plugins = await Section(flyout, Strings.ChipPlugin).ConfigureAwait(true);

        Press(await Value(plugins, "Wardrobe.esp").ConfigureAwait(true));
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Boots"]), "the plugin included").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Defined in: Wardrobe.esp");
        await Ui.Until(() => Equals(button.Content, Formats.Format(Formats.RecordsFiltersActive, 1)), "the button counting the filter").ConfigureAwait(true);
        var included = await Value(plugins, "Wardrobe.esp").ConfigureAwait(true);
        Avalonia.Automation.AutomationProperties.GetName(included).ShouldBe(Formats.Format(Formats.FacetIncluded, "Wardrobe.esp"));
        included.Classes.ShouldContain("included");

        Press(included);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Cuirass"]), "the plugin excluded").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Not Defined in: Wardrobe.esp");
        await Ui.Until(() => Chip(view) is { IsNegated: true }, "the chip turned around").ConfigureAwait(true);
        var chip = Chip(view)!;
        (await Value(plugins, "Wardrobe.esp").ConfigureAwait(true)).Classes.ShouldContain("excluded");

        Press(chip.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Flip"));
        await Ui.Until(() => records.Filters.StateOf(Chips.Offer(records, FilterKinds.Plugin, "Wardrobe.esp")!) == FacetState.Include, "the chip flipped back").ConfigureAwait(true);
        (await Value(plugins, "Wardrobe.esp").ConfigureAwait(true)).Classes.ShouldContain("included");
        Press(await Value(plugins, "Wardrobe.esp").ConfigureAwait(true));
        Press(await Value(plugins, "Wardrobe.esp").ConfigureAwait(true));
        await Ui.Until(() => records.Filters.Chips.Count == 0 && ProjectSetup.Listed(project).Count == 2, "the plugin cleared").ConfigureAwait(true);
        chips.IsEffectivelyVisible.ShouldBeFalse();

        foreach (var name in SlotNames)
        {
            records.Filters.Set(Chips.Offer(records, FilterKinds.Uses, name)!, FacetState.Include);
        }
        records.Filters.Chips.ShouldHaveSingleItem().Values.Count.ShouldBe(4);
        records.Filters.Set(Chips.Offer(records, FilterKinds.Plugin, "Armory.esp")!, FacetState.Exclude);
        Press(view.FindControl<FilterChipsView>("Chips")!.FindControl<Button>("ClearFilters")!);
        records.Filters.Chips.ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task AFacetWithManyValuesShowsTheMostHeldFirstFindsOthersBySearchAndShowsTheRestOnAsk() => Headless.Run(async () =>
    {
        string[] names = [.. Enumerable.Range(1, 12).Select(i => $"Mark{i:00}")];
        using var game = new SkyrimMo2(names);
        var armory = game.Mod("Armory");
        // Mark01 on twelve armors, Mark02 on eleven and so on, so the most held come first
        for (var i = 0; i < 12; i++)
        {
            var armor = armory.Armors.AddNew($"Armor{i:00}");
            armor.Name = $"Armor {i:00}";
            armor.Keywords = [.. names.Take(12 - i).Select(n => game.Keyword(n).ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>())];
        }
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 12, "the armors").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var flyout = Open(view.FindControl<Button>("FiltersButton")!);
        var keywords = await Section(flyout, Strings.ChipKeyword).ConfigureAwait(true);
        var section = (FacetSection)keywords.DataContext!;
        await Ui.Until(() => section.Values.Count == FacetSection.Shown, "the first values").ConfigureAwait(true);

        section.Values.Select(v => (v.Label, v.Count.Left)).ShouldBe([.. names.Take(8).Select((n, i) => (n, 12 - i))]);
        section.Searchable.ShouldBeTrue();
        Button? More() => keywords.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => Equals(b.Content, Formats.Format(Formats.FacetShowMore, 4)));
        await Ui.Until(() => More() is not null, "Show 4 More").ConfigureAwait(true);
        var more = More()!;
        Press(more);
        await Ui.Until(() => section.Values.Count == 12, "every value").ConfigureAwait(true);
        more.Content.ShouldBe(Strings.FacetShowFewer);
        keywords.GetVisualDescendants().OfType<TextBox>().Single().Text = "mark1";
        await Ui.Until(() => section.Values.Select(v => v.Label).SequenceEqual(["Mark10", "Mark11", "Mark12"]), "the values found by search").ConfigureAwait(true);

        Press(await Value(keywords, "Mark12").ConfigureAwait(true));
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Armor 00"]), "the one armor with the keyword").ConfigureAwait(true);
        // a race's or plugin's count follows the keyword's filter, the keywords' own do not
        await Ui.Until(() => records.Filters.CountOf(Chips.Offer(records, FilterKinds.Plugin, "Armory.esp")!).Left == 1, "the plugin counted with the keyword applied").ConfigureAwait(true);
        records.Filters.CountOf(Chips.Offer(records, FilterKinds.Keyword, "Mark01")!).Left.ShouldBe(12);
        window.Close();
    });

    [Fact]
    public Task AValueStaysWhereItIsWhenClickedSoASecondClickThereExcludesIt() => Headless.Run(async () =>
    {
        string[] names = [.. Enumerable.Range(1, 10).Select(i => $"Mark{i:00}")];
        using var game = new SkyrimMo2(names);
        var armory = game.Mod("Armory");
        for (var i = 0; i < 10; i++)
        {
            var armor = armory.Armors.AddNew($"Armor{i:00}");
            armor.Name = $"Armor {i:00}";
            armor.Keywords = [.. names.Take(10 - i).Select(n => game.Keyword(n).ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>())];
        }
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 10, "the armors").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var keywords = await Section(Open(view.FindControl<Button>("FiltersButton")!), Strings.ChipKeyword).ConfigureAwait(true);
        List<Button> Shown() => [.. keywords.GetVisualDescendants().OfType<Button>().Where(b => b.DataContext is FacetValue)];
        IEnumerable<string> Labels() => Shown().Select(b => ((FacetValue)b.DataContext!).Label);
        string[] first = [.. names.Take(FacetSection.Shown)];
        await Ui.Until(() => Labels().SequenceEqual(first), "the first values").ConfigureAwait(true);

        Press(Shown()[2]);
        await Ui.Until(() => records.Rows.Count == 8, "the armors with the third keyword").ConfigureAwait(true);
        Labels().ShouldBe(first);
        Press(Shown()[2]);
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Armor 08", "Armor 09"]), "the armors without it").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Lacks Keyword: Mark03");
        Labels().ShouldBe(first);

        // one past those shown is added after them
        records.Filters.Set(Chips.Offer(records, FilterKinds.Keyword, "Mark10")!, FacetState.Exclude);
        await Ui.Until(() => Labels().SequenceEqual([.. first, "Mark10"]), "the last keyword after the first ones", () => string.Join(", ", Labels())).ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task AllOfTheseInASectionLeavesTheRecordsWithEveryValueIncludedAndIsOfferedOnceOneIs() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        void Worn(string name, uint slots)
        {
            var armor = armory.Armors.AddNew(name);
            (armor.Name, armor.BodyTemplate) = (name, new Mutagen.Bethesda.Skyrim.BodyTemplate { FirstPersonFlags = (Mutagen.Bethesda.Skyrim.BipedObjectFlag)slots });
        }
        Worn("Suit", (1u << 2) | (1u << 3));
        Worn("Cuirass", 1u << 2);
        Worn("Gloves", 1u << 3);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var flyout = Open(view.FindControl<Button>("FiltersButton")!);
        var slots = await Section(flyout, Strings.ChipUses).ConfigureAwait(true);
        RadioButton Choice(string text) => slots.GetVisualDescendants().OfType<RadioButton>().Single(b => Equals(b.Content, text));
        await Value(slots, "32 Body").ConfigureAwait(true);
        (Choice(Strings.FacetAllOf).IsEffectivelyEnabled, Choice(Strings.FacetAnyOf).IsChecked).ShouldBe((false, true));
        var plugins = await Section(flyout, Strings.ChipPlugin).ConfigureAwait(true);
        await Value(plugins, "Armory.esp").ConfigureAwait(true);
        plugins.GetVisualDescendants().OfType<RadioButton>().ShouldAllBe(b => !b.IsEffectivelyVisible);

        Press(await Value(slots, "32 Body").ConfigureAwait(true));
        Press(await Value(slots, "33 Hands").ConfigureAwait(true));
        await Ui.Until(() => records.Filters.Chips.Count == 1 && records.Rows.Count == 3 && Choice(Strings.FacetAllOf).IsEffectivelyEnabled, "either slot").ConfigureAwait(true);
        Choice(Strings.FacetAllOf).IsChecked = true;
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Suit"]), "both slots").ConfigureAwait(true);
        Choice(Strings.FacetAnyOf).IsChecked.ShouldBe(false);
        Choice(Strings.FacetAnyOf).IsChecked = true;
        await Ui.Until(() => records.Rows.Count == 3, "either slot again").ConfigureAwait(true);

        Choice(Strings.FacetAllOf).IsChecked = true;
        records.Filters.ClearAll.Execute().Subscribe();
        await Ui.Until(() => !Choice(Strings.FacetAllOf).IsEffectivelyEnabled, "nothing to need all of").ConfigureAwait(true);
        (Choice(Strings.FacetAllOf).IsChecked, Choice(Strings.FacetAnyOf).IsChecked).ShouldBe((false, true));
        window.Close();
    });

    [Fact]
    public Task ASectionNoRecordLeftHoldsAValueOfHidesAndComesBackWhenOneDoes() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2(["Mark01"]);
        var cuirass = game.Mod("Armory").Armors.AddNew("Cuirass");
        cuirass.Name = "Cuirass";
        cuirass.Keywords = [game.Keyword("Mark01").ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>()];
        game.Mod("Wardrobe").Armors.AddNew("Boots").Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2, "the armors").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        window.Show();
        var flyout = Open(view.FindControl<Button>("FiltersButton")!);
        var keywords = await Section(flyout, Strings.ChipKeyword).ConfigureAwait(true);
        await Ui.Until(() => keywords.IsEffectivelyVisible, "the keywords shown").ConfigureAwait(true);

        // the keywords show as waiting to be read before any value is counted
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Plugin, "Wardrobe.esp").ConfigureAwait(true), FacetState.Include);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Boots"]), "the plugin included").ConfigureAwait(true);
        await Ui.Until(() => !keywords.IsVisible, "the keywords hidden").ConfigureAwait(true);
        ((FacetSection)keywords.DataContext!).Values.ShouldBeEmpty();
        (await Section(flyout, Strings.ChipPlugin).ConfigureAwait(true)).IsVisible.ShouldBeTrue();

        records.Filters.ClearAll.Execute().Subscribe();
        await Ui.Until(() => keywords.IsEffectivelyVisible, "the keywords back").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task NarrowingToTheSelectionsMeshesFromTheViewOptionsAddsAChipNamingItThatTheCrossTakesOff() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var records = project.Records!;
        ProjectSetup.Select(project, records.Rows.Single());
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        window.Show();
        var options = (MenuFlyout)view.FindControl<DropDownButton>("ViewOptions")!.Flyout!;
        var narrow = options.Items.OfType<MenuItem>().Single(i => Equals(i.Header, Strings.RecordsSameMeshes));

        narrow.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Ui.Until(() => Chip(view) is not null, "the same meshes chip shown").ConfigureAwait(true);
        var flip = Chip(view)!.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Flip");
        flip.Content.ShouldBe(Formats.Format(Formats.RecordsSameMeshesAs, "Cuirass"));
        flip.IsHitTestVisible.ShouldBeFalse();
        Press(Chip(view)!.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_Remove"));
        records.Filters.Chips.ShouldBeEmpty();
        await Ui.Until(() => Chip(view) is null, "the chip gone").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task NarrowingToTheSelectionsSetFromTheViewOptionsShowsItsModsPiecesOfThatDesignAndWhatTheSetLacks() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        Worn(armory.Armors.AddNew("ArmorElvenCuirass"), "Elven Armor", 32);
        Worn(armory.Armors.AddNew("ArmorElvenBoots"), "Elven Boots", 37);
        Worn(armory.Armors.AddNew("ArmorGlassCuirass"), "Glass Armor", 32);
        Worn(game.Mod("Wardrobe").Armors.AddNew("ArmorElvenGauntlets"), "Elven Gauntlets", 33);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 4, "the armors to be listed").ConfigureAwait(true);
        var records = project.Records!;
        ProjectSetup.Select(project, records.Rows.Single(r => r.Name == "Elven Boots"));
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        window.Show();
        var options = (MenuFlyout)view.FindControl<DropDownButton>("ViewOptions")!.Flyout!;
        var narrow = options.Items.OfType<MenuItem>().Single(i => Equals(i.Header, Strings.RecordsSameSet));
        narrow.IsEnabled.ShouldBeTrue();

        narrow.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Ui.Until(() => Chip(view) is not null && records.Rows.Count == 2, "the set's chip and pieces shown").ConfigureAwait(true);

        records.Rows.Select(r => r.Name).ShouldBe(["Elven Armor", "Elven Boots"], ignoreOrder: true);
        var flip = Chip(view)!.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Flip");
        flip.Content.ShouldBe(Formats.Format(Formats.RecordsSameSetOf, "Elven Boots"));
        var tipped = flip.FindAncestorOfType<DockPanel>()!;
        ToolTip.GetTip(tipped).ShouldBe($"{flip.Content}\n{Formats.Format(Formats.RecordsSameSetBare, Punctuation.List(Strings.SlotGroupHead, Strings.SlotGroupArms))}");
        window.Close();

        static void Worn(Mutagen.Bethesda.Skyrim.Armor armor, string name, int slot)
        {
            armor.Name = name;
            armor.BodyTemplate = new Mutagen.Bethesda.Skyrim.BodyTemplate { FirstPersonFlags = (Mutagen.Bethesda.Skyrim.BipedObjectFlag)(1u << (slot - 30)) };
        }
    });

    [Fact]
    public Task TypingAKindAndValueIntoTheSearchAndPressingEnterAddsItsChipAndClearsTheSearch() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        game.Mod("Wardrobe").Armors.AddNew("Boots").Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var records = project.Records!;
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        var search = view.FindControl<TextBox>("Search")!;
        window.Show();
        await Ui.Until(() => Chips.Offer(records, FilterKinds.Plugin, "Wardrobe.esp") is not null, "the plugins offered").ConfigureAwait(true);

        search.Text = "-plugin:wardrobe";
        search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });

        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Not Defined in: Wardrobe.esp");
        await Ui.Until(() => string.IsNullOrEmpty(search.Text), "the search cleared").ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Cuirass"]), "the chip to narrow the list").ConfigureAwait(true);
        search.Text = "boots";
        search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        search.Text.ShouldBe("boots");
        records.Filters.Chips.Count.ShouldBe(1);
        window.Close();
    });

    [Fact]
    public Task AListTheSearchAndFiltersEmptySaysSoAndClearsThemAndATypeWithNoRecordsSaysThat() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        game.Mod("Wardrobe").Armors.AddNew("Boots").Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        window.Show();
        var (none, noneOfKind) = (view.FindControl<Control>("NoneListed")!, view.FindControl<Control>("NoneOfKind")!);
        (none.IsVisible, noneOfKind.IsVisible).ShouldBe((false, false));

        records.Filters.Set(await Chips.Offered(records, FilterKinds.Plugin, "Wardrobe.esp").ConfigureAwait(true), FacetState.Include);
        records.Search = "zzz";
        await Ui.Until(() => none.IsEffectivelyVisible, "the empty list to say why").ConfigureAwait(true);
        noneOfKind.IsVisible.ShouldBeFalse();

        Press(view.FindControl<Button>("ClearNarrowing")!);
        await Ui.Until(() => records.Rows.Count == 2 && !none.IsVisible, "every armor back").ConfigureAwait(true);
        (records.Search, records.Filters.HasChips).ShouldBe(("", false));

        records.Kind = records.Kinds.Single(k => k.Name == "Book");
        await Ui.Until(() => noneOfKind.IsVisible, "that there are no books").ConfigureAwait(true);
        none.IsVisible.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task AMistypedFilterPrefixStaysASearchAndNamesTheRealOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);

        records.Search = "kwd:Foo";
        await records.SubmitSearch().ConfigureAwait(true);

        (records.Search, records.TypedProblem).ShouldBe(("kwd:Foo", Formats.Format(Formats.ChipTypedUnknown, "kwd", "kw")));
        records.Search = "";
        records.TypedProblem.ShouldBeNull();
    });

    // the flyout's sections, laid out
    private static ItemsControl Open(Button button)
    {
        var flyout = (Flyout)button.Flyout!;
        flyout.ShowAt(button);
        return ((FacetsView)flyout.Content!).GetVisualDescendants().OfType<ItemsControl>().First(i => i.Name == "Facets");
    }

    // a section, opened
    private static async Task<Expander> Section(ItemsControl facets, string title)
    {
        await Ui.Until(() => Find(facets, title) is not null, $"the {title} section").ConfigureAwait(true);
        var section = Find(facets, title)!;
        section.IsExpanded = true;
        return section;

        static Expander? Find(ItemsControl facets, string title) =>
            facets.GetVisualDescendants().OfType<Expander>().FirstOrDefault(e => e.DataContext is FacetSection { Title: var t } && t == title);
    }

    private static async Task<Button> Value(Expander section, string label)
    {
        Button? Find() => section.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.DataContext is FacetValue { Label: var l } && l == label);
        await Ui.Until(() => Find() is not null, $"{label} shown").ConfigureAwait(true);
        return Find()!;
    }

    // what a click runs
    private static void Press(Button button) => button.Command!.Execute(button.CommandParameter);

    private static Chip? Chip(RecordListView view) => ChipsOf(view).GetVisualDescendants().OfType<Chip>().FirstOrDefault();

    private static ItemsControl ChipsOf(RecordListView view) => view.FindControl<FilterChipsView>("Chips")!.FindControl<ItemsControl>("FilterChips")!;
}
