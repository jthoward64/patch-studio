// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.Views.Export;
using PatchStudio.Views.Import;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Settings;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views;

internal sealed partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{
    private static readonly FilePickerFileType NpcChoiceFiles = new(Strings.NpcChoicesFilter) { Patterns = ["*.txt", "*.log", "*.json"] };

    private static readonly FilePickerFileType ProjectZips = new(Strings.ProjectZipType) { Patterns = ["*" + ProjectArchive.Extension] };

    private static readonly Uri Manual = new("https://jthoward64.github.io/patch-studio/");

    private readonly Size _defaultSize;

    // the settings about to open were asked for by a modlist picker with none to pick
    private bool _addingModlist;

    public MainWindow()
    {
        InitializeComponent();
        _defaultSize = new Size(Width, Height);
        CloseGuard.Attach(this, () => ViewModel is { HoldsClosing: true }, () => ViewModel!.ResolveUnsavedAsync());
        MouseSteps.Attach(this, () => ViewModel?.Project is { Busy: not { Working: true } } project ? project.Workspaces?.Current.List : null);
        LoadLayoutMenu.SubmenuOpened += (_, _) => ViewModel?.Project?.ReadLayoutMenu();
        Closed += (_, _) =>
        {
            ViewModel?.KeepWindowSize(SizeLeft());
            ViewModel?.LetGo();
        };
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.AskToSave.RegisterHandler(async context =>
                context.SetOutput(await new SaveChangesWindow(context.Input).ShowDialog<bool?>(this).ConfigureAwait(true))));
            disposables(ViewModel.AskOverwrite.RegisterHandler(async context =>
                context.SetOutput(await new ConfirmWindow(context.Input).ShowDialog<bool>(this).ConfigureAwait(true))));
            disposables(ViewModel.AskStopWork.RegisterHandler(async context =>
                context.SetOutput(await new ConfirmWindow(context.Input).ShowDialog<bool>(this).ConfigureAwait(true))));
            disposables(ViewModel.AskRepair.RegisterHandler(async context =>
                context.SetOutput(await new RepairProjectWindow().ShowDialog<bool>(this).ConfigureAwait(true))));
            disposables(ViewModel.ShowSettings.RegisterHandler(async context =>
            {
                if (_addingModlist)
                {
                    _addingModlist = false;
                    context.Input.Selected = context.Input.Pages.OfType<ModlistsViewModel>().Single();
                }
                await new SettingsWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ShowAbout.RegisterHandler(async context =>
            {
                await new AboutWindow().ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ShowProblems.RegisterHandler(async context =>
            {
                await new ProblemsWindow(context.Input).ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.AskImportLayers.RegisterHandler(async context =>
                context.SetOutput(await new ImportLayersWindow(context.Input).ShowDialog<bool>(this).ConfigureAwait(true))));
            disposables(ViewModel.ShowImport.RegisterHandler(async context =>
            {
                await new ImportWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ShowPatcherImport.RegisterHandler(async context =>
            {
                await new PatcherImportWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ShowNpcChoicesImport.RegisterHandler(async context =>
            {
                await new NpcChoicesImportWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.PickNpcChoicesFile.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = Strings.NpcChoicesPickTitle, FileTypeFilter = [NpcChoiceFiles, FilePickerFileTypes.All] })
                    .ConfigureAwait(true);
                context.SetOutput(picked is [var file, ..] ? file.TryGetLocalPath() : null);
            }));
            disposables(ViewModel.ShowRuleImport.RegisterHandler(async context =>
            {
                await new RuleImportWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ShowExport.RegisterHandler(async context =>
            {
                await new ExportWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
                context.SetOutput(Unit.Default);
            }));
            disposables(ViewModel.ChooseRuleGroups.RegisterHandler(async context =>
                context.SetOutput(await new RuleGroupsWindow { ViewModel = context.Input }.ShowDialog<IReadOnlySet<Core.Import.ImportGroup>?>(this).ConfigureAwait(true))));
            disposables(ViewModel.ChooseModlist.RegisterHandler(async context =>
            {
                context.SetOutput(await new ModlistPickerWindow { ViewModel = context.Input }.ShowDialog<Core.Modlists.Modlist?>(this).ConfigureAwait(true));
                if (context.Input.WantsToAdd)
                {
                    _addingModlist = true;
                    ((ICommand)ViewModel.OpenSettings).Execute(null);
                }
            }));
            disposables(ViewModel.PickProjectToOpen.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions()).ConfigureAwait(true);
                context.SetOutput(picked is [var folder, ..] ? folder.TryGetLocalPath() : null);
            }));
            disposables(ViewModel.PickProjectZipToOpen.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = [ProjectZips] }).ConfigureAwait(true);
                context.SetOutput(picked is [var file, ..] ? file.TryGetLocalPath() : null);
            }));
            disposables(ViewModel.PickProjectZipToSave.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName = context.Input, FileTypeChoices = [ProjectZips] }).ConfigureAwait(true);
                context.SetOutput(picked?.TryGetLocalPath());
            }));
            disposables(ViewModel.ExplainRuleFolder.RegisterHandler(async context =>
                context.SetOutput(await new RuleFolderHelpWindow().ShowDialog<bool?>(this).ConfigureAwait(true) == true)));
            disposables(ViewModel.PickRuleFolder.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = Strings.ImportRuleFolder }).ConfigureAwait(true);
                context.SetOutput(picked is [var folder, ..] ? folder.TryGetLocalPath() : null);
            }));
            disposables(ViewModel.PickNewProjectFolder.RegisterHandler(async context =>
            {
                var picked = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(ProjectsStart()).ConfigureAwait(true),
                    SuggestedFileName = context.Input,
                    FileTypeChoices = [ProjectFolder],
                    SuggestedFileType = ProjectFolder,
                }).ConfigureAwait(true);
                context.SetOutput(picked?.TryGetLocalPath());
            }));
        });
    }

    private async void OpenManual(object? sender, RoutedEventArgs e) => await Launcher.LaunchUriAsync(Manual).ConfigureAwait(true);

    // Documents/PatchStudio once it exists, else Documents
    private static string ProjectsStart()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var projects = Path.Combine(documents, "PatchStudio");
        return Directory.Exists(projects) ? projects : documents;
    }

    // the portal gets no patterns, as its "*" filter comes back as an extension on the folder's name; Windows' dialog refuses a type without one
    private static readonly FilePickerFileType ProjectFolder = new(Strings.ProjectFolderType)
    {
        MimeTypes = ["inode/directory"],
        Patterns = OperatingSystem.IsWindows() ? ["*"] : null,
    };

    // before the window is shown, so a compositor restoring its session overrides it
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (ViewModel?.WindowSize is { } size)
        {
            (Width, Height) = (size.Width, size.Height);
            WindowState = size.Maximized ? WindowState.Maximized : WindowState.Normal;
        }
    }

    // only a window neither maximized nor minimized shows the size to unmaximize to
    private WindowSize SizeLeft()
    {
        var normal = WindowState == WindowState.Normal ? ClientSize
            : ViewModel?.WindowSize is { } last ? new Size(last.Width, last.Height)
            : _defaultSize;
        return new WindowSize(normal.Width, normal.Height, WindowState == WindowState.Maximized);
    }
}
