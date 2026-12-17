// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.Views.Tools;

/// <summary>Asks for a program that was not found; closes with the file that starts it, or null when the user does not go on.</summary>
internal sealed partial class ToolProgramWindow : Window
{
    private readonly ToolProgramViewModel? _asked;

    public ToolProgramWindow() => InitializeComponent();

    public ToolProgramWindow(ToolProgramViewModel asked)
        : this()
    {
        DataContext = _asked = asked;
        asked.PropertyChanged += Found;
    }

    protected override void OnClosed(EventArgs e)
    {
        _asked?.PropertyChanged -= Found;
        base.OnClosed(e);
    }

    private void Found(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ToolProgramViewModel.Program) && _asked!.Program is { } program)
        {
            Close(program);
        }
    }

    private async void OpenPage(object? sender, RoutedEventArgs e) => await Launcher.LaunchUriAsync(_asked!.Page).ConfigureAwait(true);

    private async void PickFile(object? sender, RoutedEventArgs e)
    {
        var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _asked!.Pick,
            FileTypeFilter = _asked.File is { } name ? [new(name) { Patterns = [name] }] : null,
        }).ConfigureAwait(true);
        if (picked is [var file, ..] && file.TryGetLocalPath() is { } path)
        {
            _asked.Program = path;
        }
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(null);
}
