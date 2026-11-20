// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views;

/// <summary>The app's name, version, licence and the components it ships.</summary>
internal sealed partial class AboutWindow : Window
{
    public AboutWindow() => InitializeComponent();

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
