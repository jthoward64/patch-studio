// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Export;

namespace PatchStudio.Views.Export;

/// <summary>Lists exported changes that do not last in game, by the mod whose rules change them back.</summary>
internal sealed partial class ConflictsWindow : Window
{
    public ConflictsWindow() => InitializeComponent();

    public ConflictsWindow(IReadOnlyList<ConflictGroup> groups)
        : this() => Groups.ItemsSource = groups;

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
