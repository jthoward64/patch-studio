// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Asks which Recipes to run and how: true to run them.</summary>
internal sealed partial class RunRecipesWindow : Window
{
    public RunRecipesWindow() => InitializeComponent();

    public RunRecipesWindow(RunRecipesViewModel run)
        : this() => DataContext = run;

    private void Run(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
