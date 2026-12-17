// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.CustomPrograms;

namespace PatchStudio.Views.CustomPrograms;

/// <summary>Asks what becomes of the plugins a program wrote: true to go on, false to drop the run.</summary>
internal sealed partial class PluginUsesWindow : Window
{
    public PluginUsesWindow() => InitializeComponent();

    public PluginUsesWindow(PluginUsesViewModel plugins)
        : this() => DataContext = plugins;

    private void Continue(object? sender, RoutedEventArgs e) => Close(true);

    private void Drop(object? sender, RoutedEventArgs e) => Close(false);
}
