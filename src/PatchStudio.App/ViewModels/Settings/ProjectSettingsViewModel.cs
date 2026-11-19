// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>The settings page for the open project's own settings, kept in its file.</summary>
internal sealed class ProjectSettingsViewModel : ReactiveObject, ISettingsPage
{
    private readonly ProjectViewModel _project;
    // the value asked of the project while it reads its files again; null otherwise
    private bool? _requested;

    public ProjectSettingsViewModel(ProjectViewModel project)
    {
        _project = project;
        Load = new LoadChoiceViewModel(project.PluginsOnly);
        Load.WhenAnyValue(l => l.PluginsOnly).Subscribe(_ => this.RaisePropertyChanged(nameof(IsDirty)));
    }

    public string Title => Strings.SettingsProject;

    public LoadChoiceViewModel Load { get; }

    /// <remarks>Clean once a change is asked of the project, and dirty again if the project ends without it.</remarks>
    public bool IsDirty => Load.PluginsOnly != (_requested ?? _project.PluginsOnly);

    public string? Apply()
    {
        _requested = Load.PluginsOnly;
        this.RaisePropertyChanged(nameof(IsDirty));
        // a failure is the project's to show
        _project.SetPluginsOnly.Execute(Load.PluginsOnly).Subscribe(_ => { }, _ => Settled(), Settled);
        return null;
    }

    private void Settled()
    {
        _requested = null;
        this.RaisePropertyChanged(nameof(IsDirty));
    }
}
