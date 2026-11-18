// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Asks for a record from a list: true once one is picked.</summary>
internal sealed partial class PickRecordWindow : Window
{
    public PickRecordWindow() => InitializeComponent();

    public PickRecordWindow(PickRecordViewModel pick)
        : this()
    {
        DataContext = pick;
        Opened += (_, _) => Picker.Focus();
    }

    private void Pick(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
