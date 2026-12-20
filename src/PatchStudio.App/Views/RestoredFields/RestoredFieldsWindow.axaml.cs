// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.RestoredFields;

namespace PatchStudio.Views.RestoredFields;

/// <summary>Picks which fields a Restored Fields layer gives back: true to use them.</summary>
internal sealed partial class RestoredFieldsWindow : Window
{
    public RestoredFieldsWindow() => InitializeComponent();

    public RestoredFieldsWindow(RestoredFieldsViewModel picker)
        : this() => DataContext = picker;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        ((RestoredFieldsViewModel)DataContext!).Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
