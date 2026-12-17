// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Patchers;

/// <summary>The installed patchers, each on or off and suggesting or not, whether mesh shape is measured, and the patchers that failed to load.</summary>
internal sealed class PatchersViewModel : ReactiveObject, IDefaultsPage
{
    private readonly CoreSettings _settings;

    /// <param name="loaded">The installed patchers.</param>
    /// <param name="settings">Which are on and suggesting.</param>
    /// <param name="open">The open project's patchers, for why some do not apply to its modlist and what the rest read and write; null when no project is open.</param>
    public PatchersViewModel(PatcherLoadResult loaded, CoreSettings settings, PatcherSessions? open = null)
    {
        _settings = settings;
        Patchers = [.. loaded.Loaded.OrderBy(p => p.Patcher.Manifest.Name, StringComparer.CurrentCulture)
            .Select(p => new PatcherRowViewModel(
                p, !settings.DisabledPatchers.Contains(p.Patcher.Manifest.Id), !settings.QuietPatchers.Contains(p.Patcher.Manifest.Id),
                open?.Closed.FirstOrDefault(c => c.Patcher.Id == p.Patcher.Manifest.Id).Reason))];
        // each patcher read on its own, so a slow one holds back only its row
        foreach (var row in open is null ? [] : Patchers)
        {
            Observable.FromAsync(() => Task.Run(() => PatcherParts.Of(open!, row.Id)))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(lines => row.Parts = lines);
        }
        Failures = [.. loaded.Failed.Select(f => $"{Path.GetFileName(f.Directory)}: {ProblemText.Of(f.Error)}")];
        (MeshShape, OffersMissing) = (settings.MeshShape, settings.OffersMissing);
        Patchers.Select(r => r.WhenAnyValue(x => x.Enabled, x => x.Suggests).Select(_ => Unit.Default))
            .Append(this.WhenAnyValue(x => x.MeshShape, x => x.OffersMissing).Select(_ => Unit.Default))
            .Merge()
            .Subscribe(_ =>
            {
                this.RaisePropertyChanged(nameof(IsDirty));
                this.RaisePropertyChanged(nameof(IsDefault));
            });
    }

    public string Title => Strings.PatchersTitle;

    public IReadOnlyList<PatcherRowViewModel> Patchers { get; }

    public IReadOnlyList<string> Failures { get; }

    public bool HasFailures => Failures.Count > 0;

    /// <summary>Whether patchers may measure what armor covers from its meshes.</summary>
    public bool MeshShape
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether patchers offer Traits for mods the load order lacks, where they can.</summary>
    public bool OffersMissing
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether every patcher is on and suggesting, without measuring mesh shape or missing mods' Traits, as they are until changed.</summary>
    public bool IsDefault => Patchers.All(r => r.Enabled && r.Suggests) && !MeshShape && !OffersMissing;

    public bool IsDirty =>
        MeshShape != _settings.MeshShape
        || OffersMissing != _settings.OffersMissing
        || Patchers.Any(r => r.Enabled == _settings.DisabledPatchers.Contains(r.Id) || r.Suggests == _settings.QuietPatchers.Contains(r.Id));

    public string? Apply()
    {
        foreach (var row in Patchers)
        {
            _ = row.Enabled ? _settings.DisabledPatchers.Remove(row.Id) : _settings.DisabledPatchers.Add(row.Id);
            _ = row.Suggests ? _settings.QuietPatchers.Remove(row.Id) : _settings.QuietPatchers.Add(row.Id);
        }
        (_settings.MeshShape, _settings.OffersMissing) = (MeshShape, OffersMissing);
        _settings.Save();
        this.RaisePropertyChanged(nameof(IsDirty));
        return null;
    }

    public void RestoreDefaults()
    {
        foreach (var row in Patchers)
        {
            row.Enabled = true;
            row.Suggests = true;
        }
        (MeshShape, OffersMissing) = (false, false);
    }
}
