// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Views.Projects;

/// <summary>What a list can be filtered by, for the Filters flyout: the kinds at the left, the chosen one's values at the right.</summary>
internal sealed partial class FacetsView : UserControl
{
    public FacetsView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        (DataContext as FilterFlyout)?.Reorder();
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        if (DataContext is FilterFlyout flyout)
        {
            flyout.Search = "";
        }
    }
}
