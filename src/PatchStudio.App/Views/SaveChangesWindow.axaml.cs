// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views;

/// <summary>Asks whether to save changes: true to save, false to discard, null to cancel.</summary>
internal sealed partial class SaveChangesWindow : Window
{
    public SaveChangesWindow() => InitializeComponent();

    public SaveChangesWindow(string message)
        : this() => Message.Text = message;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Discard(object? sender, RoutedEventArgs e) => Close(false);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(null);
}
