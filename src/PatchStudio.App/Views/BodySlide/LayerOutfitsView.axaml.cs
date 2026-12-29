// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.ViewModels.BodySlide;

namespace PatchStudio.Views.BodySlide;

/// <summary>Changes what the active BodySlide layer has built.</summary>
internal sealed partial class LayerOutfitsView : UserControl
{
    public LayerOutfitsView()
    {
        InitializeComponent();
        // before the check box, which takes the press
        Groups.AddHandler(PointerPressedEvent, GroupPressed, RoutingStrategies.Tunnel);
    }

    private void GroupPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.Shift && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && DataContext is LayerOutfitsViewModel layer
            && (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext is OutfitGroupRow group)
        {
            layer.ChooseTo(group);
            e.Handled = true;
        }
    }
}
