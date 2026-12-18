// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Platform.Storage;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Export;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Export;

internal sealed partial class ExportWindow : ReactiveWindow<ExportViewModel>
{
    private static readonly FilePickerFileType Zips = new(Strings.ExportZipType) { Patterns = ["*.zip"] };

    public ExportWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.Close.Subscribe(_ => Close()));
            disposables(ViewModel.WhenAnyValue(v => v.OutputText).Subscribe(text => OutputEditor.Text = text));
            disposables(ViewModel.PickFolder.RegisterHandler(async context =>
            {
                var start = await StorageProvider.TryGetFolderFromPathAsync(context.Input).ConfigureAwait(true);
                var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { SuggestedStartLocation = start }).ConfigureAwait(true);
                context.SetOutput(picked is [var folder, ..] ? folder.TryGetLocalPath() : null);
            }));
            disposables(ViewModel.PickArchive.RegisterHandler(async context =>
            {
                var start = Path.GetDirectoryName(context.Input) is { Length: > 0 } folder
                    ? await StorageProvider.TryGetFolderFromPathAsync(folder).ConfigureAwait(true)
                    : null;
                var picked = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    SuggestedStartLocation = start,
                    SuggestedFileName = Path.GetFileName(context.Input),
                    FileTypeChoices = [Zips],
                    DefaultExtension = "zip",
                    ShowOverwritePrompt = true,
                }).ConfigureAwait(true);
                context.SetOutput(picked?.TryGetLocalPath());
            }));
        });
    }
}
