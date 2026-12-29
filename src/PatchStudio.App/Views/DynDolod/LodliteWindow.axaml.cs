// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.DynDolod;

namespace PatchStudio.Views.DynDolod;

/// <summary>Sets how a lodlite layer makes distant terrain, objects and trees: true to use it.</summary>
internal sealed partial class LodliteWindow : Window
{
    public LodliteWindow() => InitializeComponent();

    public LodliteWindow(LodliteViewModel settings)
        : this() => DataContext = settings;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        ((LodliteViewModel)DataContext!).Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
