// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>The settings page for how the app starts and behaves.</summary>
internal sealed class GeneralViewModel(GuiSettings settings) : ReactiveObject, ISettingsPage
{
    public string Title => Strings.SettingsGeneral;

    public bool ReopenLastProject
    {
        get => settings.ReopenLastProject;
        set
        {
            if (value == settings.ReopenLastProject)
            {
                return;
            }
            settings.ReopenLastProject = value;
            settings.Save();
            this.RaisePropertyChanged();
        }
    }
}
