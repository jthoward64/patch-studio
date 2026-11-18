// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Avalonia.Platform.Storage;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Export;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Export;

internal sealed partial class ExportWindow : ReactiveWindow<ExportViewModel>
{
    public ExportWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.Close.Subscribe(_ => Close()));
            disposables(ViewModel.WhenAnyValue(v => v.OutputText).Subscribe(text => OutputEditor.Text = text));
            disposables(ViewModel.ShowConflicts.RegisterHandler(async context =>
            {
                await new ProblemsWindow(Strings.ExportConflictsTitle, context.Input).ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.PickFolder.RegisterHandler(async context =>
            {
                var start = await StorageProvider.TryGetFolderFromPathAsync(context.Input).ConfigureAwait(true);
                var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { SuggestedStartLocation = start }).ConfigureAwait(true);
                context.SetOutput(picked is [var folder, ..] ? folder.TryGetLocalPath() : null);
            }));
        });
    }
}
