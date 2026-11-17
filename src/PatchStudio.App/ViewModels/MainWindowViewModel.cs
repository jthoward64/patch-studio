// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Modlists;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels;

internal sealed class MainWindowViewModel : ReactiveObject
{
    public MainWindowViewModel(PatcherLoadResult patchers)
    {
        PatcherSummary = Formats.Format(Formats.PatcherSummary, patchers.Loaded.Count, patchers.Failed.Count);
        var canSave = this.WhenAnyValue(m => m.Project).Select(p => p is { ReadOnly: false });
        ManageModlists = ReactiveCommand.CreateFromTask(ShowModlistsAsync);
        NewProject = ReactiveCommand.CreateFromTask(NewProjectAsync);
        OpenProject = ReactiveCommand.CreateFromTask(OpenProjectAsync);
        SaveProject = ReactiveCommand.CreateFromTask(() => SaveAsync(saveAs: false), canSave);
        SaveProjectAs = ReactiveCommand.CreateFromTask(() => SaveAsync(saveAs: true), canSave);
        Observable.Merge(
                ManageModlists.ThrownExceptions, NewProject.ThrownExceptions, OpenProject.ThrownExceptions,
                SaveProject.ThrownExceptions, SaveProjectAs.ThrownExceptions)
            .Subscribe(e => Status = e.Message);
    }

    public string PatcherSummary { get; }

    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ProjectViewModel? Project
    {
        get;
        private set
        {
            var previous = field;
            this.RaiseAndSetIfChanged(ref field, value);
            previous?.Dispose();
        }
    }

    /// <summary>Asks the view to show the modlists dialog until it closes.</summary>
    public Interaction<ModlistsViewModel, Unit> ShowModlists { get; } = new();

    /// <summary>Asks the view which modlist a new project patches.</summary>
    public Interaction<ModlistPickerViewModel, Modlist?> ChooseModlist { get; } = new();

    /// <summary>Asks the view for a project file to open.</summary>
    public Interaction<Unit, string?> PickProjectToOpen { get; } = new();

    /// <summary>Asks the view where to save the project, suggesting a name.</summary>
    public Interaction<string, string?> PickProjectToSave { get; } = new();

    public ReactiveCommand<Unit, Unit> ManageModlists { get; }

    public ReactiveCommand<Unit, Unit> NewProject { get; }

    public ReactiveCommand<Unit, Unit> OpenProject { get; }

    public ReactiveCommand<Unit, Unit> SaveProject { get; }

    public ReactiveCommand<Unit, Unit> SaveProjectAs { get; }

    private static Task<ModlistLibrary> LoadLibraryAsync() => Task.Run(() => ModlistLibrary.Load(ModlistStore.DefaultPath));

    private async Task ShowModlistsAsync()
    {
        var library = await LoadLibraryAsync().ConfigureAwait(true);
        using var dialog = new ModlistsViewModel(ModlistStore.DefaultPath, library.Stored, library.Discovered);
        await ShowModlists.Handle(dialog).ConfigureAwait(true);
    }

    private async Task NewProjectAsync()
    {
        var library = await LoadLibraryAsync().ConfigureAwait(true);
        if (await ChooseModlist.Handle(new ModlistPickerViewModel(library)).ConfigureAwait(true) is { } modlist)
        {
            Project = new ProjectViewModel(null, new Project(modlist.Id, []), readOnly: false, library);
        }
    }

    private async Task OpenProjectAsync()
    {
        if (await PickProjectToOpen.Handle(Unit.Default).ConfigureAwait(true) is not { } path)
        {
            return;
        }
        var (loaded, library) = await Task.Run(() => (ProjectFile.Load(path), ModlistLibrary.Load(ModlistStore.DefaultPath))).ConfigureAwait(true);
        Project = new ProjectViewModel(path, loaded.Project, loaded.ReadOnly, library);
    }

    private async Task SaveAsync(bool saveAs)
    {
        var project = Project!;
        var path = !saveAs && project.Path is { } existing
            ? existing
            : await PickProjectToSave.Handle(project.ModlistName ?? "").ConfigureAwait(true);
        if (path is not null)
        {
            ProjectFile.Save(path, project.Project);
            project.Path = path;
        }
    }
}
