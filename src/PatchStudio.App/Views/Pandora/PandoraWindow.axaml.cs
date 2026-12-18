// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Pandora;

namespace PatchStudio.Views.Pandora;

/// <summary>Sets which behavior patches a Pandora layer applies: true to use them.</summary>
internal sealed partial class PandoraWindow : Window
{
    public PandoraWindow() => InitializeComponent();

    public PandoraWindow(PandoraViewModel settings)
        : this() => DataContext = settings;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        ((PandoraViewModel)DataContext!).Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
