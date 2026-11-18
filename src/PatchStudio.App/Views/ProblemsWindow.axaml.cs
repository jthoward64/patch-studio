// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views;

/// <summary>Lists a project's problems, one a line.</summary>
internal sealed partial class ProblemsWindow : Window
{
    public ProblemsWindow() => InitializeComponent();

    public ProblemsWindow(IReadOnlyList<string> problems)
        : this() => List.ItemsSource = problems;

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
