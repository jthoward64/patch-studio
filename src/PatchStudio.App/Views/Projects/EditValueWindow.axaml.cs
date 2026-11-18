// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Asks a new value for Edits of one kind: true once given.</summary>
internal sealed partial class EditValueWindow : Window
{
    public EditValueWindow() => InitializeComponent();

    public EditValueWindow(EditValueViewModel value)
        : this()
    {
        DataContext = value;
        Opened += (_, _) => (value.IsLink ? Picker : value.IsFlag ? Flag : (Control)Typed).Focus();
    }

    private void Apply(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
