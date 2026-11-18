// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Patchers;

/// <summary>The installed patchers, each on or off, and those that failed to load.</summary>
internal sealed class PatchersViewModel : ReactiveObject, IDefaultsPage
{
    private readonly CoreSettings _settings;

    public PatchersViewModel(PatcherLoadResult loaded, CoreSettings settings)
    {
        _settings = settings;
        Patchers = [.. loaded.Loaded.OrderBy(p => p.Patcher.Manifest.Name, StringComparer.CurrentCulture)
            .Select(p => new PatcherRowViewModel(p, !settings.DisabledPatchers.Contains(p.Patcher.Manifest.Id)))];
        Failures = [.. loaded.Failed.Select(f => $"{Path.GetFileName(f.Directory)}: {f.Error.Message}")];
        Patchers.Select(r => r.WhenAnyValue(x => x.Enabled)).Merge().Subscribe(_ =>
        {
            this.RaisePropertyChanged(nameof(IsDirty));
            this.RaisePropertyChanged(nameof(IsDefault));
        });
    }

    public string Title => Strings.PatchersTitle;

    public IReadOnlyList<PatcherRowViewModel> Patchers { get; }

    public IReadOnlyList<string> Failures { get; }

    public bool HasFailures => Failures.Count > 0;

    /// <summary>Whether every patcher is on, as they are until turned off.</summary>
    public bool IsDefault => Patchers.All(r => r.Enabled);

    public bool IsDirty => Patchers.Any(r => r.Enabled == _settings.DisabledPatchers.Contains(r.Id));

    public string? Apply()
    {
        foreach (var row in Patchers)
        {
            _ = row.Enabled ? _settings.DisabledPatchers.Remove(row.Id) : _settings.DisabledPatchers.Add(row.Id);
        }
        _settings.Save();
        this.RaisePropertyChanged(nameof(IsDirty));
        return null;
    }

    public void RestoreDefaults()
    {
        foreach (var row in Patchers)
        {
            row.Enabled = true;
        }
    }
}
