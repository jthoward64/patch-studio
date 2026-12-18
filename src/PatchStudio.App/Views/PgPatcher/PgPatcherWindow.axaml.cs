// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.PgPatcher;

namespace PatchStudio.Views.PgPatcher;

/// <summary>Sets how a PGPatcher layer patches meshes: true to use it.</summary>
internal sealed partial class PgPatcherWindow : Window
{
    public PgPatcherWindow() => InitializeComponent();

    public PgPatcherWindow(PgPatcherViewModel settings)
        : this() => DataContext = settings;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        ((PgPatcherViewModel)DataContext!).Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
