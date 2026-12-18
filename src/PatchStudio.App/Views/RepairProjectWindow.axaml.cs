// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views;

/// <summary>Asks whether to repair a project folder an unexpected close left runs in: true to repair and open it, false to not open it.</summary>
internal sealed partial class RepairProjectWindow : Window
{
    public RepairProjectWindow() => InitializeComponent();

    private void Repair(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
