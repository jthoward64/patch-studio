// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Patchers;

/// <summary>The installed patchers, each on or off, and those that failed to load.</summary>
internal sealed class PatchersViewModel(PatcherLoadResult loaded, CoreSettings settings)
{
    public IReadOnlyList<PatcherRowViewModel> Patchers { get; } =
        [.. loaded.Loaded.OrderBy(p => p.Patcher.Manifest.Name, StringComparer.CurrentCulture).Select(p => new PatcherRowViewModel(p, settings))];

    public IReadOnlyList<string> Failures { get; } = [.. loaded.Failed.Select(f => $"{Path.GetFileName(f.Directory)}: {f.Error.Message}")];

    public bool HasFailures => Failures.Count > 0;

    public ReactiveCommand<Unit, Unit> Close { get; } = ReactiveCommand.Create(() => { });
}
