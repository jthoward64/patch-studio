// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ReferencesViewTests
{
    [Fact]
    public Task ARowsMenuActsOnThePickedReferences() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var plugin = ModKey.FromFileName("Camp.esp");
        var row = new ReferenceRowViewModel(new IndexedReference(new FormKey(plugin, 0x900), new FormKey(plugin, 0x800), new FormKey(plugin, 0x700), "PlacedObject", [plugin]), "Tent", "Camp");
        IReadOnlyList<IndexedReference>? kept = null;
        var references = new ReferencesViewModel(
            _ => Task.FromResult<IReadOnlyList<ReferenceRowViewModel>>([row]),
            (_, _) => Task.FromResult(0),
            _ => Task.FromResult<IReadOnlyList<ViewModels.Traits.LinkChoice>>([]),
            r => kept = r)
        {
            IsShown = true,
        };
        references.Show(new TraitsTarget(null, []));
        var window = new Window { Width = 800, Height = 400, Content = new ReferencesView { DataContext = references } };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Any(), "the reference row").ConfigureAwait(true);
        var gridRow = window.GetVisualDescendants().OfType<DataGridRow>().Single();
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single();
        grid.SelectedItem = row;
        var menu = (gridRow.ContextFlyout ?? grid.ContextFlyout).ShouldBeOfType<MenuFlyout>();

        // a right-click on the row, bubbling to whatever control owns a menu
        gridRow.RaiseEvent(new ContextRequestedEventArgs());
        await Ui.Until(() => menu.Items.OfType<MenuItem>().All(i => i.Command is not null), "the menu's commands",
            () => $"open {menu.IsOpen}; " + string.Join("; ", menu.Items.OfType<MenuItem>().Select(i => $"{i.Header}: dc={i.DataContext?.GetType().Name} cmd={i.Command}"))).ConfigureAwait(true);
        menu.Items.OfType<MenuItem>().ShouldAllBe(i => i.IsEffectivelyEnabled);
        menu.Items.OfType<MenuItem>().Last().Command!.Execute(null);
        menu.Hide();
        window.Close();

        kept.ShouldBe([row.Reference]);
        errors.Logged.ShouldBeEmpty();
    });
}
