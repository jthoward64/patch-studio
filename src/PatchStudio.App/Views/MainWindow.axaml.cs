// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.Views.Export;
using PatchStudio.Views.Import;
using PatchStudio.Views.Modlists;
using PatchStudio.Views.Patchers;
using PatchStudio.Views.Projects;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views;

internal sealed partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{
    private static readonly FilePickerFileType ProjectFiles = new(Strings.ProjectFileType) { Patterns = ["*" + ProjectFile.Extension] };

    private bool _closing;

    public MainWindow()
    {
        InitializeComponent();
        Closing += AskBeforeClosing;
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.ShowModlists.RegisterHandler(async context =>
            {
                await new ModlistsWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.AskToSave.RegisterHandler(async context =>
                context.SetOutput(await new SaveChangesWindow(context.Input).ShowDialog<bool?>(this).ConfigureAwait(true))));
            disposables(ViewModel.ShowPatchers.RegisterHandler(async context =>
            {
                await new PatchersWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ShowLayouts.RegisterHandler(async context =>
            {
                await new LayoutsWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ShowImport.RegisterHandler(async context =>
            {
                await new ImportWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ShowExport.RegisterHandler(async context =>
            {
                await new ExportWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ChooseModlist.RegisterHandler(async context =>
                context.SetOutput(await new ModlistPickerWindow { ViewModel = context.Input }.ShowDialog<Core.Modlists.Modlist?>(this).ConfigureAwait(true))));
            disposables(ViewModel.PickProjectToOpen.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = [ProjectFiles] }).ConfigureAwait(true);
                context.SetOutput(picked is [var file, ..] ? file.TryGetLocalPath() : null);
            }));
            disposables(ViewModel.PickProjectToSave.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    SuggestedFileName = context.Input,
                    DefaultExtension = ProjectFile.Extension,
                    FileTypeChoices = [ProjectFiles],
                }).ConfigureAwait(true);
                context.SetOutput(picked?.TryGetLocalPath());
            }));
        });
    }

    // a closing window cannot wait, so cancel, ask, then close again
    private async void AskBeforeClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_closing || ViewModel?.Project is not { IsDirty: true })
        {
            return;
        }
        e.Cancel = true;
        if (await ViewModel.ResolveUnsavedAsync().ConfigureAwait(true))
        {
            _closing = true;
            Close();
        }
    }
}
