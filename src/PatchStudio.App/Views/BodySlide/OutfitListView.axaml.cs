// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.Views.Projects;

namespace PatchStudio.Views.BodySlide;

/// <summary>The outfits a modlist has, and those the active BodySlide layer has of them.</summary>
internal sealed partial class OutfitListView : UserControl
{
    private readonly GridSelection<OutfitRow> _selection;
    private IDisposable? _stepping;
    private OutfitRow? _menuRow;

    public OutfitListView()
    {
        InitializeComponent();
        _selection = new(Outfits);
        var menu = (MenuFlyout)Resources["RowMenu"]!;
        MenuItem Item(string name) => menu.Items.OfType<MenuItem>().Single(i => i.Name == name);
        var (pick, customize, add, remove) = (Item("PickMenu"), Item("CustomizeMenu"), Item("AddMenu"), Item("RemoveMenu"));
        menu.Opening += (_, _) =>
        {
            var custom = List?.IsCustom ?? false;
            (pick.IsVisible, customize.IsVisible, add.IsVisible, remove.IsVisible) = (!custom, !custom, custom, custom);
            pick.IsEnabled = List?.CanPick(_menuRow) ?? false;
            customize.IsEnabled = remove.IsEnabled = List?.CanChange(_menuRow, held: true) ?? false;
            add.IsEnabled = List?.CanChange(_menuRow, held: false) ?? false;
        };
    }

    private OutfitListViewModel? List => DataContext as OutfitListViewModel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Follow();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _stepping?.Dispose();
        _selection.Follow(null);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow();
    }

    private void Follow()
    {
        _stepping?.Dispose();
        var list = this.IsAttachedToVisualTree() ? List : null;
        _selection.Follow(list);
        _stepping = list is null ? null : Observable.Merge(list.SelectNext, list.SelectPrevious).Subscribe(_selection.Step);
    }

    // a handled press skips the grid's selecting the row; the menu opens on release regardless
    private void CellPressed(object? sender, DataGridCellPointerPressedEventArgs e) =>
        e.PointerPressedEventArgs.Handled = e.PointerPressedEventArgs.GetCurrentPoint(this).Properties.IsRightButtonPressed;

    private void RowMenuRequested(object? sender, ContextRequestedEventArgs e) => _menuRow = GridRowMenu.RowOf<OutfitRow>(e);

    private void Pick(object? sender, RoutedEventArgs e) => List?.PickInConflicts.Run(_menuRow);

    private void Customize(object? sender, RoutedEventArgs e) => List?.Customize.Run(_menuRow);

    private void Add(object? sender, RoutedEventArgs e) => List?.Add.Run(_menuRow);

    private void Remove(object? sender, RoutedEventArgs e) => List?.Remove.Run(_menuRow);

    private async void CopyName(object? sender, RoutedEventArgs e)
    {
        if (List is { } list && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(list.Names(_menuRow)).ConfigureAwait(true);
        }
    }

    private void InvertSelection(object? sender, RoutedEventArgs e) => _selection.Invert();
}
