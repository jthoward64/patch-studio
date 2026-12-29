// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>The name a target's file takes; empty for the project's own.</summary>
internal sealed class OutputNameRow(string target, string label, string name) : ReactiveObject
{
    public string Target => target;

    public string Label => label;

    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = name;
}

/// <summary>Whether records the project creates may take IDs from 001: by the game and header, or as chosen.</summary>
internal sealed record LowerRangeChoice(bool? Allowed, string Name);

/// <summary>The settings page for the open project: its name, the names its targets' files take, and the IDs its plugins give.</summary>
internal sealed class ProjectSettingsViewModel : ReactiveObject, ISettingsPage
{
    private readonly ProjectViewModel _project;
    // as the project has them, or will once the last ones applied are in it
    private Kept _kept;

    public ProjectSettingsViewModel(ProjectViewModel project)
    {
        _project = project;
        var session = project.Session!;
        var settings = session.Project;
        _kept = Kept.Of(settings);
        PluginsOnly = _kept.PluginsOnly;
        OutfitPrefix = _kept.OutfitPrefix;
        CacheBuildData = _kept.CacheBuildData;
        Measured = MeasureAsync();
        Name = _kept.Name;
        Outputs =
        [
            .. session.LayerSections(settings).Select(s => new OutputNameRow(
                s.Target, s.Target == EspWriter.Id ? Strings.WriterPlugin : s.Writer is { } w ? WriterText.Name(w) : s.Target, settings.OutputNames.GetValueOrDefault(s.Target) ?? "")),
        ];
        foreach (var row in Outputs)
        {
            row.PropertyChanged += (_, _) => this.RaisePropertyChanged(nameof(IsDirty));
        }
        LowerRange = LowerRanges.Single(c => c.Allowed == _kept.LowerRange);
        Reclaim = ReactiveCommand.Create(() =>
        {
            session.ReclaimRetiredIds();
            this.RaisePropertyChanged(nameof(Retired));
        });
    }

    public string Title => Strings.SettingsProject;

    public string Name
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsDirty));
        }
    }

    /// <summary>The target of each section, with the name its file takes.</summary>
    public IReadOnlyList<OutputNameRow> Outputs { get; }

    public IReadOnlyList<LowerRangeChoice> LowerRanges { get; } =
        [new(null, Strings.SettingsLowerRangeAutomatic), new(true, Strings.SettingsLowerRangeAllowed), new(false, Strings.SettingsLowerRangeNotAllowed)];

    public LowerRangeChoice LowerRange
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsDirty));
        }
    }

    /// <summary>Whether the editor leaves the modlist's installed framework rule files unread.</summary>
    public bool PluginsOnly
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(ReadsConfigs));
            this.RaisePropertyChanged(nameof(IsDirty));
        }
    }

    /// <summary>The other choice of <see cref="PluginsOnly"/>, for its radio button.</summary>
    public bool ReadsConfigs
    {
        get => !PluginsOnly;
        set => PluginsOnly = !value;
    }

    /// <summary>What the editor IDs of outfits created from proposals start with.</summary>
    public string OutfitPrefix
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsDirty));
        }
    }

    /// <summary>Whether builds of the project's layers keep what their next build can use.</summary>
    public bool CacheBuildData
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsDirty));
        }
    }

    /// <summary>How much the project's builds keep; empty until it is measured, or when nothing is kept.</summary>
    public string BuildDataSize
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Ends once what the project's builds keep is measured, as it was found or as the last apply left it.</summary>
    public Task Measured { get; private set; }

    /// <summary>Says how many IDs are kept for forms the project no longer has.</summary>
    public string Retired => _project.Session is { RetiredIds: > 0 and var count } ? Formats.Format(Formats.SettingsRetiredIds, count) : Strings.SettingsNoRetiredIds;

    /// <summary>Takes back the kept IDs at once, so new forms may take them.</summary>
    public ReactiveCommand<Unit, Unit> Reclaim { get; }

    public bool IsDirty => Name.Trim() != _kept.Name || LowerRange.Allowed != _kept.LowerRange || PluginsOnly != _kept.PluginsOnly || OutfitPrefix.Trim() != _kept.OutfitPrefix
        || CacheBuildData != _kept.CacheBuildData
        || Outputs.Any(o => o.Name.Trim() != (_kept.Outputs.GetValueOrDefault(o.Target) ?? ""));

    public async Task<Confirmation?> AskFirstAsync() =>
        !CacheBuildData && _kept.CacheBuildData && await SizeAsync().ConfigureAwait(true) is > 0 and var size
            ? new(Strings.BuildDataDeleteTitle, Formats.Format(Formats.BuildDataDeleteIntro, SizeText.Of(size)), Strings.BuildDataDeleteConfirm)
            : null;

    public string? Apply()
    {
        if (Name.Trim() is not { Length: > 0 } name)
        {
            return Strings.SettingsProjectNameMissing;
        }
        if (!OutfitPrefix.Trim().All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
        {
            return Strings.SettingsOutfitPrefixInvalid;
        }
        KeepAsync(new(
            name, Outputs.Where(o => o.Name.Trim().Length > 0).ToDictionary(o => o.Target, o => o.Name.Trim(), StringComparer.Ordinal), LowerRange.Allowed, PluginsOnly, OutfitPrefix.Trim(), CacheBuildData)).Watched();
        return null;
    }

    private async Task KeepAsync(Kept applied)
    {
        Keep(applied);
        try
        {
            await _project.ApplySettingsAsync(applied.Name, applied.Outputs, applied.LowerRange, applied.PluginsOnly, applied.OutfitPrefix, applied.CacheBuildData).ConfigureAwait(true);
            Measured = MeasureAsync();
        }
        catch
        {
            Keep(Kept.Of(_project.Project));
            throw;
        }
    }

    private async Task MeasureAsync() =>
        BuildDataSize = await SizeAsync().ConfigureAwait(true) is > 0 and var size ? Formats.Format(Formats.SettingsBuildDataSize, SizeText.Of(size)) : "";

    // nothing when it cannot be read
    private Task<long> SizeAsync() => _project.Session?.BuildData is not { } data ? Task.FromResult(0L) : Task.Run(() =>
    {
        try
        {
            return CacheFolder.Size(data.Root);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    });

    private void Keep(Kept kept)
    {
        _kept = kept;
        this.RaisePropertyChanged(nameof(IsDirty));
    }

    private sealed record Kept(string Name, IReadOnlyDictionary<string, string> Outputs, bool? LowerRange, bool PluginsOnly, string OutfitPrefix, bool CacheBuildData)
    {
        public static Kept Of(Project project) => new(project.Name, project.OutputNames, project.LowerRange, project.PluginsOnly, project.OutfitPrefix, project.CacheBuildData);
    }
}
