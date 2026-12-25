// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using PatchStudio.Tests;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Projects;

namespace PatchStudio.Screenshot.Tests;

/// <summary>The record list's Filters flyout open over the list, a value included and one excluded, then a search, the slots, the saved filters, a chip's editor the chips that do not fit the filters suggested for a search and those of a row, written as PNGs.</summary>
/// <remarks>Runs when <c>PATCHSTUDIO_SCREENSHOTS</c> names a folder to write them to.</remarks>
public sealed class FiltersScreenshots
{
    public static TheoryData<string> Themes => ["light", "dark"];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task TheFiltersFlyoutOpenWithAValueIncludedAndOneExcluded(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 4, "the armors to be listed").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 900, Height = 700, RequestedThemeVariant = Shots.Theme(theme), Content = view };
        window.Show();
        var button = view.FindControl<Button>("FiltersButton")!;
        var flyout = (Flyout)button.Flyout!;
        flyout.ShowAt(button);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Keyword, "ArmorLight").ConfigureAwait(true), FacetState.Include);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Uses, "33 Hands").ConfigureAwait(true), FacetState.Exclude);
        await Ui.Until(() => records.Rows.Count == 1, "the boots left").ConfigureAwait(true);
        var content = (FacetsView)flyout.Content!;
        await Ui.Until(() => content.GetVisualDescendants().OfType<Button>().Any(b => b.DataContext is FacetValue { State: not FacetState.Off }), "an active value shown").ConfigureAwait(true);
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-list-{theme}");
        records.Filters.Flyout.Selected = records.Filters.Flyout.Entries[0];
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-status-{theme}");
        records.Filters.Flyout.Search = "a";
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-search-{theme}");
        records.Filters.Flyout.Selected = records.Filters.Flyout.Entries.Single(e => e.OneAtATime);
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-slots-{theme}");
        records.Filters.Flyout.Selected = records.Filters.Flyout.Entries[^1];
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-saved-{theme}");
        flyout.Hide();

        records.Filters.Set(await Chips.Offered(records, FilterKinds.Keyword, "ArmorBoots").ConfigureAwait(true), FacetState.Include);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Plugin, "Armory.esp").ConfigureAwait(true), FacetState.Include);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Named, "").ConfigureAwait(true), FacetState.Include);
        records.Filters.Set(await Chips.Offered(records, FilterKinds.Playable, "").ConfigureAwait(true), FacetState.Include);
        await Settled().ConfigureAwait(true);
        var strip = view.FindControl<FilterChipsView>("Chips")!;
        var edit = strip.GetVisualDescendants().OfType<Button>().First(b => b.Name == "Edit");
        edit.Flyout!.ShowAt(edit);
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-chip-editor-{theme}");
        edit.Flyout.Hide();
        window.Width = 560;
        await Settled().ConfigureAwait(true);
        strip.More.Flyout!.ShowAt(strip.More);
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-chips-more-{theme}");
        strip.More.Flyout.Hide();
        window.Width = 900;
        view.FindControl<TextBox>("Search")!.Focus();
        window.KeyTextInput("ar");
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.None, null);
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-suggested-{theme}");
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
        var grid = view.FindControl<DataGrid>("Records")!;
        var menu = (MenuFlyout)grid.ContextFlyout!;
        records.Selected = records.Rows[0];
        menu.ShowAt(grid.GetVisualDescendants().OfType<DataGridRow>().First());
        await Settled().ConfigureAwait(true);
        var by = menu.Items.OfType<MenuItem>().Single(i => i.Name == "FilterByMenu");
        by.Open();
        await Settled().ConfigureAwait(true);
        by.Items.OfType<MenuItem>().First(i => i.Header is TextBlock { Text: var text } && text == PatchStudio.Resources.Strings.ChipKeyword).Open();
        await Settled().ConfigureAwait(true);
        Shots.Save(window, $"filters-by-row-{theme}");
        window.Close();

        static async Task Settled()
        {
            for (var i = 0; i < 20; i++)
            {
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                await Task.Delay(20, TestContext.Current.CancellationToken).ConfigureAwait(true);
            }
        }
    });
}
