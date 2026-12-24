// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Import;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Import;

internal sealed partial class RuleImportWindow : ReactiveWindow<RuleImportViewModel>
{
    public RuleImportWindow()
    {
        InitializeComponent();
        Rows.SelectionChanged += (_, _) => ViewModel?.Selection = [.. Rows.SelectedItems.OfType<RuleFileRowViewModel>()];
        // the grid takes Space for itself on the bubbling route
        Rows.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Space && e.KeyModifiers == KeyModifiers.None && ViewModel is { } vm)
            {
                vm.ToggleSelected.Run();
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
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
