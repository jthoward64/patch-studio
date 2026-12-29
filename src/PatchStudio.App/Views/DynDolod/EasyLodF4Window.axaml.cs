// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.Resources;
using PatchStudio.ViewModels.DynDolod;

namespace PatchStudio.Views.DynDolod;

/// <summary>Sets how an EasyLODF4 layer makes distant terrain, objects and grass: true to use it.</summary>
internal sealed partial class EasyLodF4Window : Window
{
    public EasyLodF4Window() => InitializeComponent();

    public EasyLodF4Window(EasyLodF4ViewModel settings)
        : this() => DataContext = settings;

    private EasyLodF4ViewModel Asked => (EasyLodF4ViewModel)DataContext!;

    private async void ChooseSave(object? sender, RoutedEventArgs e)
    {
        var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.EasyLodF4SavePick,
            FileTypeFilter = [new(Strings.EasyLodF4SaveFiles) { Patterns = ["*.fos"] }],
            SuggestedStartLocation = Asked.SavesFolder is { } folder ? await StorageProvider.TryGetFolderFromPathAsync(folder).ConfigureAwait(true) : null,
        }).ConfigureAwait(true);
        if (picked is [var file, ..] && file.TryGetLocalPath() is { } path)
        {
            Asked.Save = path;
        }
    }

    private void FollowNone(object? sender, RoutedEventArgs e) => Asked.Save = null;

    private void Save(object? sender, RoutedEventArgs e) => Close(true);

    private void Build(object? sender, RoutedEventArgs e)
    {
        Asked.Saving.Build = true;
        Close(true);
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
