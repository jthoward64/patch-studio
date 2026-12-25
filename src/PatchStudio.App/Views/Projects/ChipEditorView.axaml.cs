// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Views.Projects;

/// <summary>The values a filter chip takes, opened from the chip.</summary>
internal sealed partial class ChipEditorView : UserControl
{
    public ChipEditorView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is ChipEditor editor)
        {
            editor.IsOpen = true;
        }
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        if (DataContext is ChipEditor editor)
        {
            editor.IsOpen = false;
        }
    }
}
