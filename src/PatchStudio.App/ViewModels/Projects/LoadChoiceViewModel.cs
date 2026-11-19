// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Whether a project's editor reads installed patcher configs beside plugins, or plugins only.</summary>
internal sealed class LoadChoiceViewModel(bool pluginsOnly) : ReactiveObject
{
    public bool PluginsOnly
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(LoadConfigs));
        }
    } = pluginsOnly;

    /// <summary>The other choice of <see cref="PluginsOnly"/>, for its own radio button.</summary>
    public bool LoadConfigs
    {
        get => !PluginsOnly;
        set => PluginsOnly = !value;
    }
}
