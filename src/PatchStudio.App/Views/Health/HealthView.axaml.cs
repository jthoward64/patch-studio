// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.ViewModels.Health;

namespace PatchStudio.Views.Health;

internal sealed partial class HealthView : UserControl
{
    public HealthView() => InitializeComponent();

    private async void CopyListClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: FindingRowViewModel { SubjectList: { } list } } && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(list).ConfigureAwait(true);
        }
    }

    private async void OpenFileClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: FindingRowViewModel { File: { } file } } && TopLevel.GetTopLevel(this) is { Launcher: var launcher })
        {
            await launcher.LaunchFileInfoAsync(new FileInfo(file)).ConfigureAwait(true);
        }
    }
}
