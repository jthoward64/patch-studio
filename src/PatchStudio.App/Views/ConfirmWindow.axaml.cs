// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels;

namespace PatchStudio.Views;

/// <summary>Asks whether to go on: true to; with another way to go on, false for that and null for neither.</summary>
internal sealed partial class ConfirmWindow : Window
{
    public ConfirmWindow() => InitializeComponent();

    public ConfirmWindow(Confirmation confirmation)
        : this() => DataContext = confirmation;

    private void Go(object? sender, RoutedEventArgs e) => Close(true);

    private void GoOther(object? sender, RoutedEventArgs e) => Close(false);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(DataContext is Confirmation { HasOther: true } ? null : false);
}
