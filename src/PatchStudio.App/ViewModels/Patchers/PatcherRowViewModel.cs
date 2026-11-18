// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patchers;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Patchers;

/// <summary>An installed patcher the user can turn off.</summary>
/// <param name="patcher">The patcher.</param>
/// <param name="settings">Where turning it off is kept.</param>
internal sealed class PatcherRowViewModel(LoadedPatcher patcher, CoreSettings settings) : ReactiveObject
{
    public string Name => patcher.Patcher.Manifest.Name;

    public string Details { get; } = Formats.Format(
        Formats.PatcherDetails, patcher.Patcher.Manifest.Id, patcher.Patcher.Manifest.Version.ToString(), Path.GetFileName(patcher.Directory));

    public bool Enabled
    {
        get => !settings.DisabledPatchers.Contains(patcher.Patcher.Manifest.Id);
        set
        {
            if (value == Enabled)
            {
                return;
            }
            _ = value ? settings.DisabledPatchers.Remove(patcher.Patcher.Manifest.Id) : settings.DisabledPatchers.Add(patcher.Patcher.Manifest.Id);
            settings.Save();
            this.RaisePropertyChanged();
        }
    }
}
