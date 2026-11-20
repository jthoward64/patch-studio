// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Asks for a new record's editor ID, name and links: true to create it.</summary>
internal sealed partial class NewRecordWindow : Window
{
    public NewRecordWindow() => InitializeComponent();

    public NewRecordWindow(NewRecordViewModel record)
        : this()
    {
        DataContext = record;
        Opened += (_, _) => EditorIdBox.Focus();
    }

    private void Create(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
