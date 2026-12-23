// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.VoiceSynth;

namespace PatchStudio.Views.VoiceSynth;

/// <summary>Sets which silent lines an xVASynth layer makes voice files for, and with which voices: true to use them.</summary>
internal sealed partial class SynthWindow : Window
{
    public SynthWindow() => InitializeComponent();

    public SynthWindow(SynthViewModel settings)
        : this() => DataContext = settings;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        ((SynthViewModel)DataContext!).Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
