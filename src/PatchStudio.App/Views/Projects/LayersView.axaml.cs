// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>The project's layers by section; a layer is dragged by its handle within its section, moved with Alt+Up and Alt+Down, and made active
/// with a double click.</summary>
internal sealed partial class LayersView : UserControl
{
    private static readonly DataFormat<string> Dragged = DataFormat.CreateStringApplicationFormat("PatchStudio.Layer");

    public LayersView()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, Pressed, RoutingStrategies.Tunnel);
        AddHandler(DragDrop.DragOverEvent, Over);
        AddHandler(DragDrop.DropEvent, Dropped);
        AddHandler(DoubleTappedEvent, DoubleClicked);
        AddHandler(KeyDownEvent, Keyed, RoutingStrategies.Tunnel);
        AddHandler(ContextRequestedEvent, Opening, RoutingStrategies.Tunnel);
    }

    private LayersViewModel? Layers => DataContext as LayersViewModel;

    private async void Pressed(object? sender, PointerPressedEventArgs e)
    {
        if ((e.Source as Control)?.FindAncestorOfType<Border>(includeSelf: true) is not { Classes: var classes } handle || !classes.Contains("layerHandle")
            || handle.DataContext is not LayerRow row)
        {
            return;
        }
        using var data = new DataTransfer();
        data.Add(DataTransferItem.Create(Dragged, row.Id));
        await DragDrop.DoDragDropAsync(e, data, DragDropEffects.Move).ConfigureAwait(true);
    }

    private void DoubleClicked(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: LayerRow row } source && source.FindAncestorOfType<CheckBox>(includeSelf: true) is null && Layers is { } layers)
        {
            layers.Activate.Execute(row).Subscribe();
            e.Handled = true;
        }
    }

    private void Over(object? sender, DragEventArgs e) =>
        e.DragEffects = Target(e) is { } target && Layers?.CanDrop(target.Layer, target.Onto) == true ? DragDropEffects.Move : DragDropEffects.None;

    private void Dropped(object? sender, DragEventArgs e)
    {
        if (Target(e) is { } target && Layers is { } layers && layers.CanDrop(target.Layer, target.Onto))
        {
            layers.Drop.Execute(target).Subscribe();
        }
    }

    // the layer dragged, the row under the pointer, and where on it: a folder takes the layer in, a layer's upper half puts it above
    private static (string Layer, string Onto, LayerDrop Where)? Target(DragEventArgs e)
    {
        if (e.DataTransfer.TryGetValue(Dragged) is not { } layer || (e.Source as Control)?.FindAncestorOfType<TreeViewItem>(includeSelf: true) is not { } item)
        {
            return null;
        }
        return item.DataContext switch
        {
            FolderRow folder => (layer, folder.Id, LayerDrop.Into),
            LayerRow onto => (layer, onto.Id, e.GetPosition(item).Y < item.Bounds.Height / 2 ? LayerDrop.Above : LayerDrop.Below),
            _ => null,
        };
    }

    private void Keyed(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Alt || Tree.SelectedItem is not LayerRow row || Layers is not { } layers)
        {
            return;
        }
        if (e.Key is Key.Up or Key.Down)
        {
            (e.Key == Key.Up ? layers.MoveUp : layers.MoveDown).Execute(row).Subscribe();
            e.Handled = true;
        }
    }

    // the Change Type submenu holds every target but the layer's own
    private void Opening(object? sender, ContextRequestedEventArgs e)
    {
        if ((e.Source as Control)?.FindAncestorOfType<DockPanel>(includeSelf: true) is not { DataContext: LayerRow row, ContextMenu: { } menu } || Layers is not { } layers)
        {
            return;
        }
        var retype = menu.Items.OfType<MenuItem>().Single(i => i.Name == "RetypeMenu");
        retype.ItemsSource = layers.Targets.Where(t => t.Target != row.Target).Select(t => new MenuItem { Header = t.Name, Command = layers.Retype, CommandParameter = (row, t) }).ToList();
    }
}
