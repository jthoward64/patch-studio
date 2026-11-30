// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;

namespace PatchStudio.Views.Traits;

internal sealed partial class PresetEditorWindow : Window
{
    public PresetEditorWindow() => InitializeComponent();

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
