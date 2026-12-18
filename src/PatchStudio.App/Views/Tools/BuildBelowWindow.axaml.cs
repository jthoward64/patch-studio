// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.Views.Tools;

/// <summary>Asks about the layers below a run that need building: true to build them first, false to run anyway, null to not run.</summary>
internal sealed partial class BuildBelowWindow : Window
{
    public BuildBelowWindow() => InitializeComponent();

    public BuildBelowWindow(BuildBelow below)
        : this() => DataContext = below;

    private void Rebuild(object? sender, RoutedEventArgs e) => Close(true);

    private void Anyway(object? sender, RoutedEventArgs e) => Close(false);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(null);
}
