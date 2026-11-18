// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patchers;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Settings;

namespace PatchStudio.ViewModels.Patchers;

/// <summary>The installed patchers, each on or off, and those that failed to load.</summary>
internal sealed class PatchersViewModel(PatcherLoadResult loaded, CoreSettings settings) : ISettingsPage
{
    public string Title => Strings.PatchersTitle;

    public IReadOnlyList<PatcherRowViewModel> Patchers { get; } =
        [.. loaded.Loaded.OrderBy(p => p.Patcher.Manifest.Name, StringComparer.CurrentCulture).Select(p => new PatcherRowViewModel(p, settings))];

    public IReadOnlyList<string> Failures { get; } = [.. loaded.Failed.Select(f => $"{Path.GetFileName(f.Directory)}: {f.Error.Message}")];

    public bool HasFailures => Failures.Count > 0;
}
