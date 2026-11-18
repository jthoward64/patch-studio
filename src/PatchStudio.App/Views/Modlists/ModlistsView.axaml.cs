// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using PatchStudio.ViewModels.Modlists;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Modlists;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data templates in SettingsWindow.axaml")]
internal sealed partial class ModlistsView : ReactiveUserControl<ModlistsViewModel>
{
    public ModlistsView()
    {
        InitializeComponent();
        this.WhenActivated(disposables => disposables(ViewModel!.PathPicker.RegisterHandler(PickAsync)));
    }

    private async Task PickAsync(IInteractionContext<PathRequest, string?> context)
    {
        var request = context.Input;
        var storage = TopLevel.GetTopLevel(this)!.StorageProvider;
        IReadOnlyList<IStorageItem> picked = request.Folder
            ? await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = request.Title }).ConfigureAwait(true)
            : await storage.OpenFilePickerAsync(new FilePickerOpenOptions { Title = request.Title }).ConfigureAwait(true);
        context.SetOutput(picked is [var item, ..] ? item.TryGetLocalPath() : null);
    }
}
