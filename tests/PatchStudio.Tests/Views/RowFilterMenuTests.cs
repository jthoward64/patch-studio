// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>The record list's Filter By menu, opened on a row as the user does.</summary>
public sealed class RowFilterMenuTests
{
    [Fact]
    public Task ARowsMenuFiltersByWhatThatRecordHasAndByNothingElse() => Headless.Run(async () =>
    {
        using var game = Marked();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window) = await Shown(project).ConfigureAwait(true);

        var menu = await RightClick(window, records, "Cuirass").ConfigureAwait(true);
        await Ui.Until(() => Names(menu).Contains(Strings.ChipKeyword), "the keywords read", () => string.Join(", ", Names(menu))).ConfigureAwait(true);

        // quick kinds first, and no more than the record has
        Names(menu).ToList().IndexOf(Strings.ChipPlugin).ShouldBeLessThan(Names(menu).ToList().IndexOf(Strings.ChipKeyword));
        Names(menu).ShouldNotContain(Strings.ChipUses);
        Values(Group(menu, Strings.ChipPlugin)).ShouldBe(["Armory.esp"]);
        Values(Group(menu, Strings.ChipKeyword)).ShouldBe(["Mark_Shared", "Mark_Steel"]);
        // the name whole, no underscore taken for an access key
        Group(menu, Strings.ChipKeyword).Items.OfType<MenuItem>().First().Header.ShouldBeOfType<TextBlock>().Text.ShouldBe("Mark_Shared");
        // one record was read, not the list
        records.Filters.Reads.Kinds.ContainsKey(FilterKinds.Keyword).ShouldBeFalse();

        Click(Item(Group(menu, Strings.ChipKeyword), "Mark_Shared"));
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Has Keyword: Mark_Shared");
        await Chips.Shows(project, "those with the keyword", "Cuirass", "Helmet").ConfigureAwait(true);

        // the very value the Filters flyout offers
        records.Filters.StateOf(await Chips.Offered(records, FilterKinds.Keyword, "Mark_Shared").ConfigureAwait(true)).ShouldBe(FacetState.Include);
        window.Close();
    });

    [Fact]
    public Task ExcludeHidesTheRecordsWithTheValueAndAValueThatFiltersIsTickedAndTakenOff() => Headless.Run(async () =>
    {
        using var game = Marked();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window) = await Shown(project).ConfigureAwait(true);

        var menu = await RightClick(window, records, "Boots").ConfigureAwait(true);
        await Ui.Until(() => Names(menu).Contains(Strings.ChipPlugin), "the plugin").ConfigureAwait(true);
        Click(Item(Item(Group(menu, Strings.ChipPlugin), Strings.RowFilterExclude), "Wardrobe.esp"));
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Not Defined in: Wardrobe.esp");
        await Chips.Shows(project, "the other plugin's", "Cuirass", "Helmet").ConfigureAwait(true);

        menu = await RightClick(window, records, "Helmet").ConfigureAwait(true);
        await Ui.Until(() => Names(menu).Contains(Strings.ChipKeyword), "the keywords").ConfigureAwait(true);
        Click(Item(Group(menu, Strings.ChipKeyword), "Mark_Shared"));
        menu = await RightClick(window, records, "Helmet").ConfigureAwait(true);
        await Ui.Until(() => Names(menu).Contains(Strings.ChipKeyword), "the keywords again").ConfigureAwait(true);
        var shared = Item(Group(menu, Strings.ChipKeyword), "Mark_Shared");
        shared.IsChecked.ShouldBeTrue();
        Click(shared);
        records.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Not Defined in: Wardrobe.esp");
        window.Close();
    });

    [Fact]
    public Task AKindThatCannotBeTurnedAroundOffersNoExclude() => Headless.Run(async () =>
    {
        using var game = Marked();
        using var project = ProjectSetup.Open(game.Write());
        var (records, window) = await Shown(project).ConfigureAwait(true);

        var menu = await RightClick(window, records, "Boots").ConfigureAwait(true);
        await Ui.Until(() => Names(menu).Contains(Strings.ChipFlag), "the flag").ConfigureAwait(true);

        Values(Group(menu, Strings.ChipFlag)).ShouldBe([Strings.FlagUnflagged]);
        Group(menu, Strings.ChipFlag).Items.Count.ShouldBe(1);
        window.Close();
    });

    [Fact]
    public Task AmongEveryTypeARowOffersOnlyTheKindsOfItsOwn() => Headless.Run(async () =>
    {
        using var game = Marked();
        game.Mod("Purse").MiscItems.AddNew("Coin").Name = "Coin";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var records = project.Records!;
        records.Kind = records.Kinds.Single(k => k.IsAll);
        await Ui.Until(() => records.Rows.Any(r => r.Name == "Coin") && records.Rows.Any(r => r.Name == "Cuirass"), "every type").ConfigureAwait(true);
        await Ui.Until(() => records.Filters.Offers.Count > 0, "the filters").ConfigureAwait(true);

        string[] Kinds(string name) => [.. records.Filters.KindsOf(records.Rows.Single(r => r.Name == name), costly: false).Select(k => k.Id)];
        Kinds("Cuirass").ShouldBe(["plugin", "outfit", "race", "uses", "flag"], ignoreOrder: true);
        Kinds("Coin").ShouldBe(["plugin", "flag"], ignoreOrder: true);
        var coin = records.Rows.Single(r => r.Name == "Coin");
        (await records.Filters.ValuesOf(coin, records.Filters.KindsOf(coin, costly: false)).ConfigureAwait(true)).SelectMany(g => g.Values).Select(v => v.Text)
            .ShouldBe(["Defined in: Purse.esp", $"{Strings.ChipFlag}: {Strings.FlagUnflagged}"]);
    });

    private static SkyrimMo2 Marked()
    {
        var game = new SkyrimMo2(["Mark_Shared", "Mark_Steel", "Mark_Other"]);
        var armory = game.Mod("Armory");
        Add(armory, "Cuirass", "Mark_Shared", "Mark_Steel");
        Add(armory, "Helmet", "Mark_Shared");
        Add(game.Mod("Wardrobe"), "Boots", "Mark_Other");
        return game;

        void Add(Mutagen.Bethesda.Skyrim.SkyrimMod mod, string name, params string[] keywords)
        {
            var armor = mod.Armors.AddNew(name);
            armor.Name = name;
            armor.Keywords = [.. keywords.Select(k => game.Keyword(k).ToLink<Mutagen.Bethesda.Skyrim.IKeywordGetter>())];
        }
    }

    private static async Task<(RecordListViewModel Records, Window Window)> Shown(ProjectViewModel project)
    {
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var window = new Window { Width = 1400, Height = 600, Content = new RecordListView { DataContext = project.Records } };
        window.Show();
        return (project.Records!, window);
    }

    private static async Task<MenuItem> RightClick(Window window, RecordListViewModel records, string name)
    {
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        var menu = grid.ContextFlyout.ShouldBeOfType<MenuFlyout>();
        menu.Hide();
        DataGridRow? Row() => window.GetVisualDescendants().OfType<DataGridRow>().FirstOrDefault(r => r is { IsVisible: true, DataContext: RecordRowViewModel row } && row.Name == name);
        await Ui.Until(() => records.Rows.Any(r => r.Name == name) && Row() is { Bounds.Height: > 0 }, $"the row of {name}").ConfigureAwait(true);
        var at = Row()!.TranslatePoint(new Point(Row()!.Bounds.Width / 4, Row()!.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Right);
        window.MouseUp(at, MouseButton.Right);
        await Ui.Until(() => menu.IsOpen, "the row menu").ConfigureAwait(true);
        return menu.Items.OfType<MenuItem>().Single(i => i.Name == "FilterByMenu");
    }

    private static IEnumerable<string?> Names(MenuItem menu) => menu.Items.OfType<MenuItem>().Select(NameOf);

    private static string? NameOf(MenuItem item) => AutomationProperties.GetName(item) ?? item.Header as string;

    private static MenuItem Item(MenuItem menu, string name) => menu.Items.OfType<MenuItem>().Single(i => NameOf(i) == name);

    private static MenuItem Group(MenuItem menu, string title) => Item(menu, title);

    private static IEnumerable<string?> Values(MenuItem group) => group.Items.OfType<MenuItem>().Where(i => i.ToggleType == MenuItemToggleType.CheckBox).Select(NameOf);

    private static void Click(MenuItem item) => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
}
