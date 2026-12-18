// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views;

/// <summary>Lists what went wrong in what was just done.</summary>
internal sealed partial class ProblemsWindow : Window
{
    public ProblemsWindow() => InitializeComponent();

    public ProblemsWindow(IProblemList problems)
        : this() => DataContext = problems;

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
