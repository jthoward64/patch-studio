// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>The settings page for how the app starts and behaves.</summary>
internal sealed class GeneralViewModel : ReactiveObject, IDefaultsPage
{
    private readonly GuiSettings _settings;

    /// <param name="settings">The settings kept.</param>
    /// <param name="caches">The cache folder's row, which acts at once rather than on apply.</param>
    public GeneralViewModel(GuiSettings settings, CachesViewModel caches)
    {
        _settings = settings;
        Caches = caches;
        ReopenLastProject = settings.ReopenLastProject;
        PreviewSex = PreviewSexes.Single(c => c.Sex == settings.PreviewSex);
    }

    public string Title => Strings.SettingsGeneral;

    public CachesViewModel Caches { get; }

    public IReadOnlyList<SexChoice> PreviewSexes { get; } = [new(MaleFemaleGender.Male, Strings.SexMale), new(MaleFemaleGender.Female, Strings.SexFemale)];

    public bool ReopenLastProject
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            WorkingCopyChanged();
        }
    }

    public SexChoice PreviewSex
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            WorkingCopyChanged();
        }
    }

    public bool IsDefault => ReopenLastProject == GuiSettings.DefaultReopenLastProject && PreviewSex.Sex == GuiSettings.DefaultPreviewSex;

    public bool IsDirty => ReopenLastProject != _settings.ReopenLastProject || PreviewSex.Sex != _settings.PreviewSex;

    public string? Apply()
    {
        _settings.ReopenLastProject = ReopenLastProject;
        _settings.PreviewSex = PreviewSex.Sex;
        _settings.Save();
        this.RaisePropertyChanged(nameof(IsDirty));
        return null;
    }

    public void RestoreDefaults()
    {
        ReopenLastProject = GuiSettings.DefaultReopenLastProject;
        PreviewSex = PreviewSexes.Single(c => c.Sex == GuiSettings.DefaultPreviewSex);
    }

    private void WorkingCopyChanged()
    {
        this.RaisePropertyChanged(nameof(IsDirty));
        this.RaisePropertyChanged(nameof(IsDefault));
    }
}
