// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.BodySlide;

namespace PatchStudio.Views.BodySlide;

/// <summary>Changes how a custom layer has the selected outfits built: their preset, sliders and zaps.</summary>
internal sealed partial class OutfitSettingsView : UserControl
{
    public OutfitSettingsView() => InitializeComponent();

    private void ResetSlider(object? sender, RoutedEventArgs e) => ((sender as Control)?.DataContext as SliderRow)?.Reset();

    private void ResetZap(object? sender, RoutedEventArgs e) => ((sender as Control)?.DataContext as ZapRow)?.Reset();
}
