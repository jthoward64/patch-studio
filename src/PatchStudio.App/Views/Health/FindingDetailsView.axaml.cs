// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.ViewModels.Health;

namespace PatchStudio.Views.Health;

internal sealed partial class FindingDetailsView : UserControl
{
    public FindingDetailsView() => InitializeComponent();

    private void ToggleClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SubjectRowViewModel row })
        {
            row.IsExpanded = !row.IsExpanded;
        }
    }

    private async void CopyListClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is FindingItem { Row.SubjectList: { } list } && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(list).ConfigureAwait(true);
        }
    }

    private async void OpenFileClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is FindingItem { Row.File: { } file } && TopLevel.GetTopLevel(this) is { Launcher: var launcher })
        {
            await launcher.LaunchFileInfoAsync(new FileInfo(file)).ConfigureAwait(true);
        }
    }
}
