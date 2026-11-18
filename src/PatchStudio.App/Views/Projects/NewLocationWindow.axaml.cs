// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Asks for a new location's editor ID, name and parent: true to create it.</summary>
internal sealed partial class NewLocationWindow : Window
{
    public NewLocationWindow() => InitializeComponent();

    public NewLocationWindow(NewLocationViewModel location)
        : this()
    {
        DataContext = location;
        Opened += (_, _) => EditorIdBox.Focus();
    }

    private void Create(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
