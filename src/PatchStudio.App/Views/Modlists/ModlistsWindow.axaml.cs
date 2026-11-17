// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia.Platform.Storage;
using PatchStudio.ViewModels.Modlists;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Modlists;

internal sealed partial class ModlistsWindow : ReactiveWindow<ModlistsViewModel>
{
    public ModlistsWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.PathPicker.RegisterHandler(PickAsync));
            disposables(ViewModel.Save.Where(saved => saved).Subscribe(_ => Close()));
            disposables(ViewModel.Cancel.Subscribe(_ => Close()));
        });
    }

    private async Task PickAsync(IInteractionContext<PathRequest, string?> context)
    {
        var request = context.Input;
        IReadOnlyList<IStorageItem> picked = request.Folder
            ? await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = request.Title }).ConfigureAwait(true)
            : await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = request.Title }).ConfigureAwait(true);
        context.SetOutput(picked is [var item, ..] ? item.TryGetLocalPath() : null);
    }
}
