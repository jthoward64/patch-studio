// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Previsibine;

namespace PatchStudio.Views.Previsibine;

/// <summary>Asks which cells a previs layer builds; closes with whether to build them.</summary>
internal sealed partial class PrevisWindow : Window
{
    public PrevisWindow() => InitializeComponent();

    public PrevisWindow(PrevisViewModel settings)
        : this() => DataContext = settings;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
