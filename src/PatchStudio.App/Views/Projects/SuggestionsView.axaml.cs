// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.Views.Projects;

/// <summary>The filters suggested under the search as it is typed.</summary>
internal sealed partial class SuggestionsView : UserControl
{
    public SuggestionsView() => InitializeComponent();

    // the marks do what they say themselves
    private void RowTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control tapped && tapped.FindAncestorOfType<FacetMarks>(includeSelf: true) is null)
        {
            (DataContext as FilterSuggestions)?.Choose(tapped.DataContext);
        }
    }
}
