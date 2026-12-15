// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>What a Recipe run did; closes true to flag the records whose suggestions clashed.</summary>
internal sealed partial class RecipeRunResultWindow : Window
{
    public RecipeRunResultWindow() => InitializeComponent();

    public RecipeRunResultWindow(RecipeRunResult result)
        : this()
    {
        Recipe.Text = result.Recipe;
        Summary.Text = result.Summary;
        Types.ItemsSource = result.Types;
        Types.IsVisible = result.Types.Count > 0;
        Made.Text = result.MadeText;
        Made.IsVisible = result.MadeText is not null;
        Unchanged.IsVisible = result.Unchanged;
        Clashes.ItemsSource = result.Clashes;
        ClashSection.IsVisible = FlagButton.IsVisible = result.Clashes.Count > 0;
        Problems.ItemsSource = result.Problems;
        ProblemSection.IsVisible = result.Problems.Count > 0;
    }

    private void Flag(object? sender, RoutedEventArgs e) => Close(true);

    private void Dismiss(object? sender, RoutedEventArgs e) => Close(false);
}
