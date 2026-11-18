// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>The settings page for how the app starts and behaves.</summary>
internal sealed class GeneralViewModel(GuiSettings settings) : ReactiveObject, ISettingsPage
{
    public string Title => Strings.SettingsGeneral;

    public IReadOnlyList<SexChoice> PreviewSexes { get; } = [new(MaleFemaleGender.Male, Strings.SexMale), new(MaleFemaleGender.Female, Strings.SexFemale)];

    public SexChoice PreviewSex
    {
        get => PreviewSexes.Single(c => c.Sex == settings.PreviewSex);
        set
        {
            if (value.Sex == settings.PreviewSex)
            {
                return;
            }
            settings.PreviewSex = value.Sex;
            settings.Save();
            this.RaisePropertyChanged();
        }
    }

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
