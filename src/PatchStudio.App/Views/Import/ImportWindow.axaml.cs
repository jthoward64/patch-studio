// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Platform.Storage;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Import;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Import;

internal sealed partial class ImportWindow : ReactiveWindow<ImportViewModel>
{
    public ImportWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.Close.Subscribe(_ => Close()));
            disposables(ViewModel.PickSpriggitFolder.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = Strings.ImportSpriggit }).ConfigureAwait(true);
                context.SetOutput(picked is [var folder, ..] ? folder.TryGetLocalPath() : null);
            }));
        });
    }
}
