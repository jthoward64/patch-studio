// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>The Edits one layer makes, on records of every type.</summary>
internal sealed partial class LayerEditsWindow : Window
{
    public LayerEditsWindow() => InitializeComponent();

    public LayerEditsWindow(LayerEdits shown)
        : this()
    {
        Title = Formats.Format(Formats.LayerEditsTitle, shown.Layer);
        List.DataContext = shown.Edits;
    }

    private void Dismiss(object? sender, RoutedEventArgs e) => Close();
}
