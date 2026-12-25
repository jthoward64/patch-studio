// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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
    public Task AValuesCheckIncludesItItsCrossedCircleExcludesItAndClickingEitherAgainClearsItWhileTheChipsAndTheFlyoutStayInStep() => Headless.Run(async () =>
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

        (Mark(plugins, "Wardrobe.esp", "Include").IsChecked, Mark(plugins, "Wardrobe.esp", "Exclude").IsChecked).ShouldBe((true, false));

        Click(Mark(plugins, "Wardrobe.esp", "Exclude"));
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Cuirass"]), "the plugin excluded").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Not Defined in: Wardrobe.esp");
        await Ui.Until(() => Chip(view) is { IsNegated: true }, "the chip turned around").ConfigureAwait(true);
        var chip = Chip(view)!;
        // the same button, not one made again
        (await Value(plugins, "Wardrobe.esp").ConfigureAwait(true)).ShouldBeSameAs(included);
        included.Classes.ShouldContain("excluded");
        (Mark(plugins, "Wardrobe.esp", "Include").IsChecked, Mark(plugins, "Wardrobe.esp", "Exclude").IsChecked).ShouldBe((false, true));

        Press(chip.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Flip"));
        await Ui.Until(() => records.Filters.StateOf(Chips.Offer(records, FilterKinds.Plugin, "Wardrobe.esp")!) == FacetState.Include, "the chip flipped back").ConfigureAwait(true);
        (await Value(plugins, "Wardrobe.esp").ConfigureAwait(true)).Classes.ShouldContain("included");
        Click(Mark(plugins, "Wardrobe.esp", "Include"));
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
    public Task AChosenKindShowsEveryValueTheMostHeldFirstAndASearchShowsTheFirstOfEachKindAndTheRestOnAsk() => Headless.Run(async () =>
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
        var section = Chips.Section(records.Filters, FilterKinds.Keyword);
        await Ui.Until(() => section.Values.Count == 12, "every value").ConfigureAwait(true);
        section.Values.Select(v => (v.Label, v.Count.Left)).ShouldBe([.. names.Select((n, i) => (n, 12 - i))]);

        flyout.FindControl<TextBox>("FacetSearch")!.Text = "mark";
        await Ui.Until(() => section.Values.Count == FacetSection.Shown && Headings(flyout).SequenceEqual([Strings.ChipKeyword]), "the first values of the one kind found").ConfigureAwait(true);
        flyout.FindControl<ListBox>("Entries")!.SelectedItem.ShouldBeNull();
        Button? More() => flyout.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.DataContext is FacetMore);
        await Ui.Until(() => Equals(More()?.Content, Formats.Format(Formats.FacetShowMore, 4)), "Show 4 More").ConfigureAwait(true);
        Press(More()!);
        (section.Values.Count, section.MoreText).ShouldBe((12, Strings.FacetShowFewer));
        flyout.FindControl<TextBox>("FacetSearch")!.Text = "mark1";
        await Ui.Until(() => section.Values.Select(v => v.Label).SequenceEqual(["Mark10", "Mark11", "Mark12"]), "the values found by search").ConfigureAwait(true);

        Press(await Value(keywords, "Mark12").ConfigureAwait(true));
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Armor 00"]), "the one armor with the keyword").ConfigureAwait(true);
        // a race's or plugin's count follows the keyword's filter, the keywords' own do not
        await Ui.Until(() => records.Filters.CountOf(Chips.Offer(records, FilterKinds.Plugin, "Armory.esp")!).Left == 1, "the plugin counted with the keyword applied").ConfigureAwait(true);
        records.Filters.CountOf(Chips.Offer(records, FilterKinds.Keyword, "Mark01")!).Left.ShouldBe(12);
        window.Close();
    });

    [Fact]
    public Task AValueStaysWhereItIsWhenIncludedOrExcluded() => Headless.Run(async () =>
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
        IEnumerable<string> Labels() => keywords.FindControl<ItemsControl>("Facets")!.GetVisualDescendants().OfType<Button>().Where(b => b.Name == "Value")
            .OrderBy(b => b.TranslatePoint(default, keywords)!.Value.Y).Select(b => ((FacetValue)b.DataContext!).Label);
        await Ui.Until(() => Labels().SequenceEqual(names), "the values").ConfigureAwait(true);

        Click(Mark(keywords, "Mark03", "Include"));
        await Ui.Until(() => records.Rows.Count == 8, "the armors with the third keyword").ConfigureAwait(true);
        Labels().ShouldBe(names);
        Click(Mark(keywords, "Mark03", "Exclude"));
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Armor 08", "Armor 09"]), "the armors without it").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Lacks Keyword: Mark03");
        Labels().ShouldBe(names);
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
        var slots = await Section(flyout, Strings.ColumnSlots).ConfigureAwait(true);
        RadioButton Choice(string text) => slots.GetVisualDescendants().OfType<RadioButton>().Single(b => b.IsEffectivelyVisible && Equals(b.Content, text));
        await Value(slots, "32 Body").ConfigureAwait(true);
        (Choice(Strings.FacetAllOf).IsEffectivelyEnabled, Choice(Strings.FacetAnyOf).IsChecked).ShouldBe((false, true));
        var plugins = await Section(flyout, Strings.ChipPlugin).ConfigureAwait(true);
        await Value(plugins, "Armory.esp").ConfigureAwait(true);
        plugins.GetVisualDescendants().OfType<RadioButton>().ShouldAllBe(b => !b.IsEffectivelyVisible);
        await Section(flyout, Strings.ColumnSlots).ConfigureAwait(true);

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
    public Task AKindNoRecordLeftHoldsAValueOfIsFaintInItsPlaceUntilOneDoes() => Headless.Run(async () =>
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
        await Value(keywords, "Mark01").ConfigureAwait(true);
        var entries = records.Filters.Flyout.Entries;
        List<string> titles = [.. entries.Select(e => e.Title)];
        titles.ShouldBe([Strings.FacetStatus, Strings.ChipPlugin, Strings.ChipFramework, Strings.ChipOutfit, Strings.ChipRace, Strings.ColumnSlots, Strings.ChipKeyword, Strings.TraitsTitle,
            Strings.ChipFlag, Strings.SavedFilters]);
        var entry = entries.Single(e => e.Title == Strings.ChipKeyword);
        entry.IsEmpty.ShouldBeFalse();

        records.Filters.Set(await Chips.Offered(records, FilterKinds.Plugin, "Wardrobe.esp").ConfigureAwait(true), FacetState.Include);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Boots"]) && entry.IsEmpty, "the plugin included and the keywords faint").ConfigureAwait(true);
        entries.Select(e => e.Title).ShouldBe(titles);
        // what was shown stays, counted none
        Chips.Section(records.Filters, FilterKinds.Keyword).Values.Select(v => (v.Label, v.CountText)).ShouldBe([("Mark01", "0")]);
        (await Value(keywords, "Mark01").ConfigureAwait(true)).Classes.ShouldContain("empty");

        records.Filters.ClearAll.Execute().Subscribe();
        await Ui.Until(() => !entry.IsEmpty, "the keywords back").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task SlotsSwitchBetweenThoseUsedAndTheOnlyOnesUsedAndOpenAtTheOneThatFilters() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        foreach (var (name, flags) in new[] { ("Suit", (1u << 2) | (1u << 3)), ("Cuirass", 1u << 2) })
        {
            var armor = armory.Armors.AddNew(name);
            (armor.Name, armor.BodyTemplate) = (name, new Mutagen.Bethesda.Skyrim.BodyTemplate { FirstPersonFlags = (Mutagen.Bethesda.Skyrim.BipedObjectFlag)flags });
        }
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2, "the armors").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var flyout = Open(view.FindControl<Button>("FiltersButton")!);
        var which = flyout.FindControl<SegmentedSwitch>("Which")!;
        await Section(flyout, Strings.ChipPlugin).ConfigureAwait(true);
        await Value(flyout, "Armory.esp").ConfigureAwait(true);
        which.IsEffectivelyVisible.ShouldBeFalse();

        await Section(flyout, Strings.ColumnSlots).ConfigureAwait(true);
        await Value(flyout, "33 Hands").ConfigureAwait(true);
        (which.IsEffectivelyVisible, which.SelectedValue).ShouldBe((true, false));
        which.Items.OfType<Segment>().Select(s => s.Content).ShouldBe([Strings.ChipUses, Strings.ChipUsesOnly]);
        Click(which.Items.OfType<Segment>().Last());
        await Ui.Until(() => records.Filters.Flyout.Rows.OfType<FacetValue>().All(v => v.Offer.Kind == FilterKinds.UsesOnly), "the only slots").ConfigureAwait(true);
        Press(await Value(flyout, "32 Body").ConfigureAwait(true));
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Cuirass"]), "the armor of just the body").ConfigureAwait(true);

        var slots = records.Filters.Flyout.Entries.Single(e => e.OneAtATime);
        slots.ActiveText.ShouldBe("1");
        slots.ShowsSecond = false;
        await Section(flyout, Strings.ChipPlugin).ConfigureAwait(true);
        await Section(flyout, Strings.ColumnSlots).ConfigureAwait(true);
        which.SelectedValue.ShouldBe(true);
        window.Close();
    });

    [Fact]
    public Task YesOrNoFiltersAreTogetherUnderStatusAndThoseThatCannotBeTurnedAroundCannotBeExcluded() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Cuirass").Name = "Cuirass";
        armory.Armors.AddNew("Nameless");
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2, "the armors").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var flyout = Open(view.FindControl<Button>("FiltersButton")!);
        await Section(flyout, Strings.FacetStatus).ConfigureAwait(true);
        await Value(flyout, Strings.ChipChanged).ConfigureAwait(true);

        // no heading each, and what no record is stays
        records.Filters.Flyout.Rows.Cast<FacetValue>().Select(v => (v.Label, v.IsEmpty)).ShouldBe([(Strings.ChipNamed, false), (Strings.ChipPlayable, false), (Strings.ChipChanged, true)]);
        Mark(flyout, Strings.ChipChanged, "Exclude").IsVisible.ShouldBeFalse();
        double Left(string label) => Mark(flyout, label, "Include").TranslatePoint(default, flyout)!.Value.X;
        Left(Strings.ChipChanged).ShouldBe(Left(Strings.ChipNamed));
        Click(Mark(flyout, Strings.ChipNamed, "Exclude"));
        await Ui.Until(() => records.Rows.Count == 1 && records.Rows[0].Name.Length == 0, "the nameless armor").ConfigureAwait(true);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe(Strings.ChipNotNamed);
        records.Filters.Flyout.Entries.Single(e => e.Title == Strings.FacetStatus).ActiveText.ShouldBe("1");

        // found by search under the one heading, over the first found
        records.Filters.Flyout.Search = Strings.ChipPlayable;
        await Value(flyout, Strings.ChipPlayable).ConfigureAwait(true);
        Headings(flyout).ShouldBe([Strings.FacetStatus]);
        records.Filters.Flyout.Search = "e";
        await Value(flyout, Strings.ChipNamed).ConfigureAwait(true);
        Headings(flyout).Count(h => h == Strings.FacetStatus).ShouldBe(1);
        window.Close();
    });

    [Fact]
    public Task SavedFiltersAreTheLastItemOfTheFlyoutWhereTheyAreSavedAndApplied() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        game.Mod("Wardrobe").Armors.AddNew("Boots").Name = "Boots";
        using var project = ProjectSetup.Open(game.Write(), filters: TestFilters.New());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 2, "the armors").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var flyout = Open(view.FindControl<Button>("FiltersButton")!);
        await Section(flyout, Strings.ChipPlugin).ConfigureAwait(true);
        Press(await Value(flyout, "Wardrobe.esp").ConfigureAwait(true));
        await Ui.Until(() => records.Rows.Count == 1, "the boots").ConfigureAwait(true);
        flyout.FindControl<ItemsControl>("Facets")!.IsEffectivelyVisible.ShouldBeTrue();

        await Section(flyout, Strings.SavedFilters).ConfigureAwait(true);
        var saved = flyout.GetVisualDescendants().OfType<SavedFiltersView>().Single();
        await Ui.Until(() => saved.IsEffectivelyVisible, "the saved filters shown").ConfigureAwait(true);
        flyout.FindControl<ItemsControl>("Facets")!.IsEffectivelyVisible.ShouldBeFalse();
        saved.FindControl<TextBox>("FilterName")!.Text = "Boots only";
        Press(saved.FindControl<Button>("SaveFilter")!);
        records.Filters.ClearAll.Execute().Subscribe();
        await Ui.Until(() => records.Rows.Count == 2, "every armor again").ConfigureAwait(true);
        Button? Apply() => saved.FindControl<ItemsControl>("SavedFilterRows")!.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => Equals(b.Content, "Boots only"));
        await Ui.Until(() => Apply() is not null, "the saved filter listed").ConfigureAwait(true);
        Press(Apply()!);
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Boots"]), "the saved filter applied").ConfigureAwait(true);

        // closed and opened again it is where it was, with no search left in it
        flyout.FindControl<TextBox>("FacetSearch")!.Text = "ward";
        var button = view.FindControl<Button>("FiltersButton")!;
        button.Flyout!.Hide();
        await Ui.Until(() => records.Filters.Flyout.Search.Length == 0, "the search cleared").ConfigureAwait(true);
        records.Filters.Flyout.SavedShown.ShouldBeTrue();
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

    // the flyout's content, laid out
    private static FacetsView Open(Button button)
    {
        var flyout = (Flyout)button.Flyout!;
        flyout.ShowAt(button);
        return (FacetsView)flyout.Content!;
    }

    // the flyout, its values those of the kind clicked at the left
    private static async Task<FacetsView> Section(FacetsView flyout, string title)
    {
        var entries = flyout.FindControl<ListBox>("Entries")!;
        FacetEntry? Find() => entries.Items.OfType<FacetEntry>().FirstOrDefault(e => e.Title == title);
        await Ui.Until(() => Find() is not null, $"{title} at the left").ConfigureAwait(true);
        entries.SelectedItem = Find();
        ((FilterFlyout)flyout.DataContext!).Selected.ShouldBe(Find());
        return flyout;
    }

    private static async Task<Button> Value(FacetsView flyout, string label)
    {
        Button? Find() => Shown<Button>(flyout, label, "Value").FirstOrDefault();
        await Ui.Until(() => Find() is not null, $"{label} shown").ConfigureAwait(true);
        return Find()!;
    }

    // a value's Include or Exclude button
    private static ToggleButton Mark(FacetsView flyout, string label, string name) => Shown<ToggleButton>(flyout, label, name).First();

    private static IEnumerable<T> Shown<T>(FacetsView flyout, string label, string name) where T : Control =>
        flyout.GetVisualDescendants().OfType<T>().Where(b => b.Name == name && b.DataContext is FacetValue { Label: var l } && l == label);

    private static IEnumerable<string> Headings(FacetsView flyout) => ((FilterFlyout)flyout.DataContext!).Rows.OfType<FacetSection>().Select(s => s.Title);

    // a click as a screen reader makes it, pressing or unpressing the button too
    private static void Click(ToggleButton button) => ((IToggleProvider)ControlAutomationPeer.CreatePeerForElement(button)).Toggle();

    // what a click runs
    private static void Press(Button button) => button.Command!.Execute(button.CommandParameter);

    private static Chip? Chip(RecordListView view) => ChipsOf(view).GetVisualDescendants().OfType<Chip>().FirstOrDefault();

    private static ItemsControl ChipsOf(RecordListView view) => view.FindControl<FilterChipsView>("Chips")!.FindControl<ItemsControl>("FilterChips")!;
}
