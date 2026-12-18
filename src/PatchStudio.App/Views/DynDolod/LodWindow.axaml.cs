// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.DynDolod;

namespace PatchStudio.Views.DynDolod;

/// <summary>Sets how a DynDOLOD layer makes distant detail: true to use it.</summary>
internal sealed partial class LodWindow : Window
{
    public LodWindow() => InitializeComponent();

    public LodWindow(LodViewModel settings)
        : this() => DataContext = settings;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        ((LodViewModel)DataContext!).Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
