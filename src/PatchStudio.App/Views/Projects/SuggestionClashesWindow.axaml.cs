// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views.Projects;

/// <summary>Lists the suggestions the wand left out for clashing: true to flag their records Suspect.</summary>
internal sealed partial class SuggestionClashesWindow : Window
{
    public SuggestionClashesWindow() => InitializeComponent();

    public SuggestionClashesWindow(IReadOnlyList<string> clashes)
        : this() => List.ItemsSource = clashes;

    private void Flag(object? sender, RoutedEventArgs e) => Close(true);

    private void Dismiss(object? sender, RoutedEventArgs e) => Close(false);
}
