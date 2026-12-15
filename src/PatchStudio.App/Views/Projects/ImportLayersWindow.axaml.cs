// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Picks which of a zip's layers come into the open project: true to bring them in.</summary>
internal sealed partial class ImportLayersWindow : Window
{
    public ImportLayersWindow() => InitializeComponent();

    public ImportLayersWindow(ImportLayersViewModel import)
        : this() => DataContext = import;

    private void Use(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
