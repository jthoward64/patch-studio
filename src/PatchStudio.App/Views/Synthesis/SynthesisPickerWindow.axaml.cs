// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.ViewModels.Synthesis;

namespace PatchStudio.Views.Synthesis;

/// <summary>Picks a Synthesis patcher to run: true to go on.</summary>
internal sealed partial class SynthesisPickerWindow : Window
{
    public SynthesisPickerWindow() => InitializeComponent();

    public SynthesisPickerWindow(SynthesisPickerViewModel picker)
        : this() => DataContext = picker;

    private async void Browse(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SynthesisPickerViewModel picker
            && await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple = false }).ConfigureAwait(true) is [var folder, ..]
            && folder.TryGetLocalPath() is { } path)
        {
            picker.Folder = path;
        }
    }

    private async void BrowseConfig(object? sender, RoutedEventArgs e)
    {
        var settings = new FilePickerFileType(Strings.SynthesisConfig) { Patterns = [SynthesisPipeline.Settings] };
        if (DataContext is SynthesisPickerViewModel picker
            && await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = false, FileTypeFilter = [settings] }).ConfigureAwait(true) is [var file, ..]
            && file.TryGetLocalPath() is { } path)
        {
            picker.Config = path;
        }
    }

    private void Use(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
