// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.Views.Traits;

internal sealed partial class PresetEditorWindow : Window
{
    private IDisposable? _replacing;

    public PresetEditorWindow() => InitializeComponent();

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _replacing = (DataContext as PresetEditorViewModel)?.AskReplace.RegisterHandler(async context =>
            context.SetOutput(await new ConfirmWindow(context.Input).ShowDialog<bool>(this).ConfigureAwait(true)));
    }

    protected override void OnClosed(EventArgs e)
    {
        _replacing?.Dispose();
        base.OnClosed(e);
    }

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
