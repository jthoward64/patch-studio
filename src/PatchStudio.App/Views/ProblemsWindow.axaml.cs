// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views;

/// <summary>Lists a project's problems, or other findings, one a line.</summary>
internal sealed partial class ProblemsWindow : Window
{
    public ProblemsWindow() => InitializeComponent();

    public ProblemsWindow(IReadOnlyList<string> problems)
        : this() => List.ItemsSource = problems;

    public ProblemsWindow(string title, IReadOnlyList<string> lines)
        : this(lines) => Title = title;

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
