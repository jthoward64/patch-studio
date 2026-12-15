// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Asks which layer a change the active layer cannot hold goes into: true to go on.</summary>
internal sealed partial class LayerOfferWindow : Window
{
    public LayerOfferWindow() => InitializeComponent();

    public LayerOfferWindow(LayerOfferViewModel offer)
        : this() => DataContext = offer;

    private void Use(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
