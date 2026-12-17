// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.BodySlide;

namespace PatchStudio.Views.BodySlide;

/// <summary>Chooses what a BodySlide layer has built: true to use it.</summary>
internal sealed partial class BodySlideWindow : Window
{
    public BodySlideWindow() => InitializeComponent();

    public BodySlideWindow(BodySlideViewModel choices)
        : this() => DataContext = choices;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
