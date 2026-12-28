// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ReferencesViewTests
{
    [Fact]
    public Task TheMenuKeyAndEnterActOnTheSelectionAndRightClickingARowActsOnItAloneWithoutSelectingItAndOnTheWholeSelectionWhenItIsInIt() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var plugin = ModKey.FromFileName("Camp.esp");
        ReferenceRowViewModel Row(uint id) =>
            new(new IndexedReference(new FormKey(plugin, id), new FormKey(plugin, 0x800), new FormKey(plugin, 0x700), "PlacedObject", [plugin]), "Tent", "Camp");
        ReferenceRowViewModel[] rows = [Row(0x900), Row(0x901)];
        IReadOnlyList<IndexedReference>? kept = null;
        var references = new ReferencesViewModel(
            _ => Task.FromResult<IReadOnlyList<ReferenceRowViewModel>>(rows),
            (_, _) => Task.FromResult(0),
            _ => Task.FromResult<IReadOnlyList<ViewModels.Traits.LinkChoice>>([]),
            r => kept = r)
        {
            IsShown = true,
        };
        references.Show(new TraitsTarget([]));
        var window = new Window { Width = 800, Height = 400, Content = new ReferencesView { DataContext = references } };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Count() == 2, "the reference rows").ConfigureAwait(true);
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single();
        var menu = grid.ContextFlyout.ShouldBeOfType<MenuFlyout>();
        var open = menu.Items.OfType<MenuItem>().Last();
        void Click(Point at)
        {
            window.MouseDown(at, MouseButton.Right);
            window.MouseUp(at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
        }
        async Task<IReadOnlyList<IndexedReference>> RightClick(ReferenceRowViewModel row)
        {
            var target = window.GetVisualDescendants().OfType<DataGridRow>().Single(r => ReferenceEquals(r.DataContext, row));
            Click(target.TranslatePoint(new Point(target.Bounds.Width / 4, target.Bounds.Height / 2), window)!.Value);
            await Ui.Until(() => menu.IsOpen && open.IsEffectivelyEnabled, "the row's menu").ConfigureAwait(true);
            kept = null;
            open.Command!.Execute(null);
            menu.Hide();
            Dispatcher.UIThread.RunJobs();
            return kept!;
        }

        grid.SelectedItem = rows[0];
        grid.Focus();
        window.KeyPress(Key.Apps, RawInputModifiers.None, PhysicalKey.ContextMenu, null);
        window.KeyRelease(Key.Apps, RawInputModifiers.None, PhysicalKey.ContextMenu, null);
        await Ui.Until(() => menu.IsOpen && open.IsEffectivelyEnabled, "the menu from the Menu key").ConfigureAwait(true);
        kept = null;
        open.Command!.Execute(null);
        menu.Hide();
        Dispatcher.UIThread.RunJobs();
        var keyed = kept;
        grid.Focus();
        kept = null;
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Dispatcher.UIThread.RunJobs();
        var entered = kept;
        var selectedOnEnter = grid.SelectedItem;

        var lone = await RightClick(rows[1]).ConfigureAwait(true);
        var selectedAfter = grid.SelectedItems.Cast<object>().ToList();
        grid.SelectAll();
        var both = await RightClick(rows[0]).ConfigureAwait(true);
        Click(new Point(400, window.Bounds.Height - 10));
        var openedOffRows = menu.IsOpen;
        window.Close();

        keyed.ShouldBe([rows[0].Reference]);
        entered.ShouldBe([rows[0].Reference]);
        selectedOnEnter.ShouldBe(rows[0]);
        lone.ShouldBe([rows[1].Reference]);
        selectedAfter.ShouldBe([rows[0]]);
        both.ShouldBe([rows[0].Reference, rows[1].Reference], ignoreOrder: true);
        openedOffRows.ShouldBeFalse();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheBaseInGameTellsEachBaseItMayHaveOnHover() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var plugin = ModKey.FromFileName("Camp.esp");
        var row = new ReferenceRowViewModel(
            new IndexedReference(new FormKey(plugin, 0x900), new FormKey(plugin, 0x800), new FormKey(plugin, 0x700), "PlacedObject", [plugin]), "Tent", "Camp", "2 possible", "Hut (50% chance)\nUnchanged");
        using var references = new ReferencesViewModel(
            _ => Task.FromResult<IReadOnlyList<ReferenceRowViewModel>>([row]), (_, _) => Task.FromResult(0), _ => Task.FromResult<IReadOnlyList<ViewModels.Traits.LinkChoice>>([]), _ => { })
        {
            IsShown = true,
        };
        references.Show(new TraitsTarget([]));
        var window = new Window { Width = 800, Height = 400, Content = new ReferencesView { DataContext = references } };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Any(), "the reference row").ConfigureAwait(true);

        var cell = window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "2 possible");
        ToolTip.GetTip(cell).ShouldBe("Hut (50% chance)\nUnchanged");
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task AReferenceInAPrecombinedMeshIsMarkedWithAReasonOnHover() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var plugin = ModKey.FromFileName("Camp.esp");
        ReferenceRowViewModel Row(uint id, bool precombined) =>
            new(new IndexedReference(new FormKey(plugin, id), new FormKey(plugin, 0x800), new FormKey(plugin, 0x700), "PlacedObject", [plugin]), "Tent", "Camp", Precombined: precombined);
        ReferenceRowViewModel[] rows = [Row(0x900, true), Row(0x901, false)];
        using var references = new ReferencesViewModel(
            _ => Task.FromResult<IReadOnlyList<ReferenceRowViewModel>>(rows), (_, _) => Task.FromResult(0), _ => Task.FromResult<IReadOnlyList<ViewModels.Traits.LinkChoice>>([]), _ => { })
        {
            IsShown = true,
        };
        references.Show(new TraitsTarget([]));
        var window = new Window { Width = 1000, Height = 400, Content = new ReferencesView { DataContext = references } };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Count() == 2, "the reference rows").ConfigureAwait(true);

        var mark = window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Text == "⚠" && t.IsVisible).ShouldHaveSingleItem();
        mark.DataContext.ShouldBe(rows[0]);
        ToolTip.GetTip(mark).ShouldBe(Strings.PrecombinedReference);
        window.GetVisualDescendants().OfType<TextBlock>().ShouldContain(t => t.IsVisible && t.Text == "⚠ " + references.Warning);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });
}
