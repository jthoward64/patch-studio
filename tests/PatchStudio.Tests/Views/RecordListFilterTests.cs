// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class RecordListFilterTests
{
    [Fact]
    public Task TheFiltersCollapseIntoAPopupWhenEitherOfTheirLinesWrapsAndCountThoseInUse() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var records = project.Records!;
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        var filters = view.FindControl<Button>("FiltersButton")!;
        var panel = view.FindControl<StackPanel>("FilterPanel")!;
        var inline = view.FindControl<ContentControl>("InlineFilters")!;
        window.Show();

        await Ui.Until(() => view.Bounds.Width > 0, "the list laid out").ConfigureAwait(true);
        filters.IsVisible.ShouldBeFalse();
        inline.Content.ShouldBe(panel);
        window.Width = 480;
        await Ui.Until(() => filters.IsVisible, "the filters collapsed").ConfigureAwait(true);
        inline.Content.ShouldBeNull();
        ((Flyout)filters.Flyout!).Content.ShouldBe(panel);
        filters.Content.ShouldBe(Strings.RecordsFilters);
        records.Plugin = records.Plugins.Single(p => p.Plugin is not null);
        await Ui.Until(() => Equals(filters.Content, Formats.Format(Formats.RecordsFiltersActive, 1)), "one filter counted", () => $"{filters.Content}").ConfigureAwait(true);
        window.Width = 1400;
        await Ui.Until(() => !filters.IsVisible, "the filters back inline").ConfigureAwait(true);
        inline.Content.ShouldBe(panel);
        window.Close();
    });

    [Fact]
    public Task NarrowingToTheSelectionsMeshesShowsAChipNamingItThatClearsIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var records = project.Records!;
        ProjectSetup.Select(project, records.Rows.Single());
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        var chip = view.FindControl<Border>("SameMeshesChip")!;
        window.Show();
        var narrow = view.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, Strings.RecordsSameMeshes));
        await Ui.Until(() => narrow.IsEffectivelyEnabled, "a selection to narrow to").ConfigureAwait(true);

        narrow.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        records.SameMeshesAs.ShouldBe(Formats.Format(Formats.RecordsSameMeshesAs, "Cuirass"));
        chip.IsVisible.ShouldBeTrue();
        narrow.IsVisible.ShouldBeFalse();
        chip.GetVisualDescendants().OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        records.SameMeshesOnly.ShouldBeFalse();
        chip.IsVisible.ShouldBeFalse();
        narrow.IsVisible.ShouldBeTrue();
        window.Close();
    });
}
