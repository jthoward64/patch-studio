// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.DynDolod;

namespace PatchStudio.Views.DynDolod;

/// <summary>Asks how a grass cache layer makes the cache; closes with whether to use it.</summary>
internal sealed partial class GrassWindow : Window
{
    public GrassWindow() => InitializeComponent();

    public GrassWindow(GrassViewModel settings)
        : this() => DataContext = settings;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        ((GrassViewModel)DataContext!).Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
