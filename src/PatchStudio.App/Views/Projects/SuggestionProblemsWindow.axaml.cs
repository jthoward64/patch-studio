// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views.Projects;

/// <summary>Lists the meshes the wand could not read, record by record.</summary>
internal sealed partial class SuggestionProblemsWindow : Window
{
    public SuggestionProblemsWindow() => InitializeComponent();

    public SuggestionProblemsWindow(IReadOnlyList<string> problems)
        : this() => List.ItemsSource = problems;

    private void Dismiss(object? sender, RoutedEventArgs e) => Close();
}
