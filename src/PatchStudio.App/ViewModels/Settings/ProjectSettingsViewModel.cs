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

    public ProjectSettingsViewModel(ProjectViewModel project)
    {
        _project = project;
        Load = new LoadChoiceViewModel(project.PluginsOnly);
        Load.WhenAnyValue(l => l.PluginsOnly).Subscribe(_ => this.RaisePropertyChanged(nameof(IsDirty)));
    }

    public string Title => Strings.SettingsProject;

    public LoadChoiceViewModel Load { get; }

    public bool IsDirty => Load.PluginsOnly != _project.PluginsOnly;

    public string? Apply()
    {
        // dirty until the project has read its files again; a failure is the project's to show
        _project.SetPluginsOnly.Execute(Load.PluginsOnly).Subscribe(_ => this.RaisePropertyChanged(nameof(IsDirty)), _ => this.RaisePropertyChanged(nameof(IsDirty)));
        return null;
    }
}
