// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Platform.Storage;
using PatchStudio.ViewModels.Import;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Import;

internal sealed partial class RuleImportWindow : ReactiveWindow<RuleImportViewModel>
{
    public RuleImportWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.Close.Subscribe(_ => Close()));
            disposables(ViewModel.PickFiles.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = context.Input, AllowMultiple = true }).ConfigureAwait(true);
                context.SetOutput([.. picked.Select(f => f.TryGetLocalPath()).OfType<string>()]);
            }));
            disposables(ViewModel.ChooseFolders.RegisterHandler(async context =>
                context.SetOutput(await new RuleFoldersWindow { ViewModel = context.Input }.ShowDialog<IReadOnlyDictionary<string, string>?>(this).ConfigureAwait(true))));
        });
    }
}
