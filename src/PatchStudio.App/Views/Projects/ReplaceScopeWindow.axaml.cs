// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Asks which records linking to a form to change: true to go on.</summary>
internal sealed partial class ReplaceScopeWindow : Window
{
    public ReplaceScopeWindow() => InitializeComponent();

    public ReplaceScopeWindow(ReplaceScopeViewModel scope)
        : this() => DataContext = scope;

    private void Next(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
