// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Dock.Avalonia.Controls;
using Dock.Model.Core;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Inspection;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>The panels of the default layout stay usable in small windows.</summary>
[Collection("Culture")]
public sealed class WorkspaceWidthTests
{
    private static readonly string[] Toolbar = ["NewRecord", "FiltersButton", "SavedFiltersButton", "Search", "ViewOptions", "Counted", "ClearFilters", "PART_Remove"];

    private const string LongName = "Ancient Nordic Honored Guard's Reinforced Ceremonial Plate Cuirass of the Northern Reaches";

    private const string LongKeyword = "ArmorMaterialAncientNordicHonoredGuardReinforcedCeremonialPlate";

    [Theory]
    [InlineData(1024)]
    [InlineData(1280)]
    [InlineData(1920)]
    public Task TheInspectorsValueColumnHasRoomForAValue(double width) => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = ProjectSetup.Open(game.Write());
        var window = await Shown(project, width).ConfigureAwait(true);
        project.Inspector!.ChangedOnly = false;
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        DataGrid? Fields() => window.GetVisualDescendants().OfType<InspectorView>().FirstOrDefault()?.FindControl<DataGrid>("Fields");

        await Ui.Until(() => project.Inspector is { Rows.Count: > 0 } && Fields() is { Bounds.Width: > 0 } f && f.Columns.All(c => c.ActualWidth > 0), "the record's fields").ConfigureAwait(true);
        window.UpdateLayout();

        var fields = Fields()!;
        fields.Columns[1].ActualWidth.ShouldBeGreaterThanOrEqualTo(100);
        fields.Columns.Sum(c => c.ActualWidth).ShouldBeLessThanOrEqualTo(fields.Bounds.Width + 1);
        window.Close();
    });

    [Theory]
    [InlineData("en", 1024)]
    [InlineData("en", 1280)]
    [InlineData("de", 1024)]
    [InlineData("de", 1280)]
    public Task EveryControlAboveTheRecordListIsInsideItsPanelAndLongTextIsCutBeforeTheChipsButton(string language, double width) => Headless.Run(async () =>
    {
        var saved = (CultureInfo.CurrentUICulture, CultureInfo.DefaultThreadCurrentUICulture, CultureInfo.CurrentCulture, CultureInfo.DefaultThreadCurrentCulture);
        Languages.Apply(language);
        try
        {
            using var game = Armory();
            using var project = ProjectSetup.Open(game.Write());
            var window = await Shown(project, width).ConfigureAwait(true);
            var records = project.Records!;
            records.Filters.Set(await Chips.Offered(records, FilterKinds.Keyword, LongKeyword).ConfigureAwait(true), FacetState.Exclude);
            var view = window.GetVisualDescendants().OfType<RecordListView>().Single();
            await Ui.Until(() => view.GetVisualDescendants().OfType<Chip>().Any() && records.Rows.Count == 1, "the filter's chip").ConfigureAwait(true);
            window.UpdateLayout();

            Control[] shown =
            [
                view.GetVisualDescendants().OfType<SearchComboBox>().First(),
                .. Toolbar
                    .Select(n => view.GetVisualDescendants().OfType<Control>().Single(c => c.Name == n)),
            ];
            foreach (var control in shown)
            {
                var at = control.TranslatePoint(default, view)!.Value;
                control.Bounds.Width.ShouldBeGreaterThan(0, control.Name);
                at.X.ShouldBeGreaterThanOrEqualTo(0, control.Name);
                (at.X + control.Bounds.Width).ShouldBeLessThanOrEqualTo(view.Bounds.Width + 0.5, control.Name);
            }
            Rect At(string name) => shown.Single(c => c.Name == name) is var c ? new Rect(c.TranslatePoint(default, view)!.Value, c.Bounds.Size) : default;
            At("PART_Remove").Intersects(At("ClearFilters")).ShouldBeFalse();
            window.Close();
        }
        finally
        {
            (CultureInfo.CurrentUICulture, CultureInfo.DefaultThreadCurrentUICulture, CultureInfo.CurrentCulture, CultureInfo.DefaultThreadCurrentCulture) = saved;
        }
    });

    [Fact]
    public Task ANameTooLongForItsColumnEndsInAnEllipsisAndItsTooltipHasAllOfIt() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = ProjectSetup.Open(game.Write());
        var window = await Shown(project, 1280).ConfigureAwait(true);
        TextBlock? Name() => window.GetVisualDescendants().OfType<DataGridCell>().SelectMany(c => c.GetVisualDescendants().OfType<TextBlock>())
            .FirstOrDefault(t => t.Text == LongName && t.DataContext is RecordRowViewModel);
        await Ui.Until(() => Name() is { Bounds.Width: > 0 }, "the long name's row").ConfigureAwait(true);

        var name = Name()!;
        name.TextLayout.TextLines.ShouldHaveSingleItem().HasCollapsed.ShouldBeTrue();
        ToolTip.GetTip(name).ShouldBe(LongName);
        window.Close();
    });

    [Fact]
    public Task ANarrowListKeepsTheEditorIdWhichTellsRecordsOfOneNameApart() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = ProjectSetup.Open(game.Write());
        var window = await Shown(project, 1280).ConfigureAwait(true);
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        window.UpdateLayout();

        grid.Columns.Where(c => c.IsVisible).Select(c => c.Tag).ShouldBe(["Flag", "Name", "EditorId"], ignoreOrder: true);
        window.Close();
    });

    [Theory]
    [InlineData(1024)]
    [InlineData(1280)]
    [InlineData(2560)]
    public Task EveryPanelsTabIsInSightItsTitleCutOnlyForLackOfRoomAndWholeInItsTooltip(double width) => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = ProjectSetup.Open(game.Write());
        var window = await Shown(project, width).ConfigureAwait(true);
        window.UpdateLayout();

        var strips = window.GetVisualDescendants().OfType<ToolTabStrip>().ToArray();
        strips.Select(s => s.ItemCount).ShouldBe([2, 6], ignoreOrder: true);
        foreach (var strip in strips)
        {
            var tabs = strip.GetVisualDescendants().OfType<ToolTabStripItem>().ToArray();
            foreach (var tab in tabs)
            {
                var title = tab.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == ((IDockable)tab.DataContext!).Title);
                var right = tab.TranslatePoint(new Point(tab.Bounds.Width, 0), strip)!.Value.X;
                right.ShouldBeLessThanOrEqualTo(strip.Bounds.Width + 0.5, title.Text);
                title.TranslatePoint(new Point(title.Bounds.Width, 0), tab)!.Value.X.ShouldBeLessThanOrEqualTo(tab.Bounds.Width, title.Text);
                ToolTip.GetTip(tab).ShouldBe(title.Text);
            }
            var cut = tabs.SelectMany(t => t.GetVisualDescendants().OfType<TextBlock>()).Any(t => t.TextLayout.TextLines.Any(l => l.HasCollapsed));
            cut.ShouldBe(width < 2560 && strip.ItemCount == 6);
        }
        window.Close();
    });

    private static SkyrimMo2 Armory()
    {
        var game = new SkyrimMo2(LongKeyword);
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("LongCuirass").Name = LongName;
        var held = armory.Armors.AddNew("Boots");
        held.Name = "Boots";
        held.Keywords = [game.Keyword(LongKeyword).ToLink<IKeywordGetter>()];
        return game;
    }

    private static async Task<Window> Shown(ProjectViewModel project, double width)
    {
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        var window = new Window { Width = width, Height = 800, Content = new ProjectView { DataContext = project } };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<RecordListView>().Any(v => v.Bounds.Width > 0), "the record list").ConfigureAwait(true);
        return window;
    }
}
