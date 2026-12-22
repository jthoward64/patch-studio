// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.LipSync;

namespace PatchStudio.Views.LipSync;

/// <summary>Sets which mods' voice files a LipGenerator layer makes lip data for: true to use them.</summary>
internal sealed partial class LipWindow : Window
{
    public LipWindow() => InitializeComponent();

    public LipWindow(LipViewModel settings)
        : this() => DataContext = settings;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        ((LipViewModel)DataContext!).Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
