// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Synthesis;

namespace PatchStudio.Views.Synthesis;

/// <summary>Edits a Synthesis patcher's settings before it runs: true to run.</summary>
internal sealed partial class SynthesisSettingsWindow : Window
{
    public SynthesisSettingsWindow() => InitializeComponent();

    public SynthesisSettingsWindow(SynthesisSettingsViewModel settings)
        : this() => DataContext = settings;

    private void Use(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SynthesisSettingsViewModel settings && settings.Check())
        {
            Close(true);
        }
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
