// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Tests;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Projects;

namespace PatchStudio.Screenshot.Tests;

/// <summary>The record list's Filters flyout open over the list, a value included and one excluded, written as PNGs.</summary>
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
        FilterOffer? Offer(FilterKind kind, string name) => records.Filters.OffersOf(kind).FirstOrDefault(o => o.Name == name);
        await Ui.Until(() => Offer(FilterKinds.Keyword, "ArmorLight") is not null && Offer(FilterKinds.Uses, "33 Hands") is not null, "the values offered").ConfigureAwait(true);
        records.Filters.Set(Offer(FilterKinds.Keyword, "ArmorLight")!, FacetState.Include);
        records.Filters.Set(Offer(FilterKinds.Uses, "33 Hands")!, FacetState.Exclude);
        await Ui.Until(() => records.Rows.Count == 1, "the boots left").ConfigureAwait(true);
        var button = view.FindControl<Button>("FiltersButton")!;
        var flyout = (Flyout)button.Flyout!;
        flyout.ShowAt(button);
        var content = (ScrollViewer)flyout.Content!;
        await Ui.Until(() => content.GetVisualDescendants().OfType<Expander>().Count(e => e.IsExpanded) >= 2, "the active sections open").ConfigureAwait(true);
        for (var i = 0; i < 20; i++)
        {
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            await Task.Delay(20, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        Shots.Save(window, $"filters-list-{theme}");
        Shots.Save(TopLevel.GetTopLevel(content)!, $"filters-flyout-{theme}");
        window.Close();
    });
}
