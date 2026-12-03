// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views.Import;

/// <summary>Says what folder to pick for Rules From a Folder: true to go on to pick one, null when closed.</summary>
internal sealed partial class RuleFolderHelpWindow : Window
{
    public RuleFolderHelpWindow() => InitializeComponent();

    private void Choose(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
