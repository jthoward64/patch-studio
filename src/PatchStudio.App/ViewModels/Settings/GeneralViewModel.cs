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
        AutoSync = settings.AutoSync;
        PreviewSex = PreviewSexes.Single(c => c.Sex == settings.PreviewSex);
        Language = Languages.Single(l => l.Culture == settings.Language);
    }

    public string Title => Strings.SettingsGeneral;

    public CachesViewModel Caches { get; }

    public IReadOnlyList<SexChoice> PreviewSexes { get; } = [new(MaleFemaleGender.Male, Strings.SexMale), new(MaleFemaleGender.Female, Strings.SexFemale)];

    public IReadOnlyList<LanguageChoice> Languages { get; } = Resources.Languages.All;

    public bool ReopenLastProject
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            WorkingCopyChanged();
        }
    }

    /// <summary>Whether the Outfit view's Sync turns itself on where women's and men's keywords match.</summary>
    public bool AutoSync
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

    /// <remarks>Takes effect when the app next starts.</remarks>
    public LanguageChoice Language
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            WorkingCopyChanged();
        }
    }

    public bool IsDefault => ReopenLastProject == GuiSettings.DefaultReopenLastProject && AutoSync == GuiSettings.DefaultAutoSync && PreviewSex.Sex == GuiSettings.DefaultPreviewSex && Language.Culture is null;

    public bool IsDirty => ReopenLastProject != _settings.ReopenLastProject || AutoSync != _settings.AutoSync || PreviewSex.Sex != _settings.PreviewSex || Language.Culture != _settings.Language;

    public string? Apply()
    {
        _settings.ReopenLastProject = ReopenLastProject;
        _settings.AutoSync = AutoSync;
        _settings.PreviewSex = PreviewSex.Sex;
        _settings.Language = Language.Culture;
        _settings.Save();
        this.RaisePropertyChanged(nameof(IsDirty));
        return null;
    }

    public void RestoreDefaults()
    {
        ReopenLastProject = GuiSettings.DefaultReopenLastProject;
        AutoSync = GuiSettings.DefaultAutoSync;
        PreviewSex = PreviewSexes.Single(c => c.Sex == GuiSettings.DefaultPreviewSex);
        Language = Languages[0];
    }

    private void WorkingCopyChanged()
    {
        this.RaisePropertyChanged(nameof(IsDirty));
        this.RaisePropertyChanged(nameof(IsDefault));
    }
}
