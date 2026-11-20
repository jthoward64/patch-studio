// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Patchers;

/// <summary>An installed patcher the user can turn off, or keep on without its suggestions.</summary>
/// <param name="patcher">The patcher.</param>
/// <param name="enabled">Whether it is on as the page opens.</param>
/// <param name="suggests">Whether its Recipes suggest as the page opens.</param>
/// <param name="closed">Why it does not apply to the open project's modlist; null when it does, or no project is open.</param>
/// <param name="parts">What it reads in game and writes on export, a line each; empty when no project is open.</param>
internal sealed class PatcherRowViewModel(LoadedPatcher patcher, bool enabled, bool suggests, string? closed = null, IReadOnlyList<string>? parts = null) : ReactiveObject
{
    public string Id => patcher.Patcher.Manifest.Id;

    public string Name => patcher.Patcher.Manifest.Name;

    public string Details { get; } = Formats.Format(
        Formats.PatcherDetails, patcher.Patcher.Manifest.Id, patcher.Patcher.Manifest.Version.ToString(), Path.GetFileName(patcher.Directory));

    /// <summary>Says why it is not active for the open project's modlist; null when it is, or no project is open.</summary>
    public string? Inactive { get; } = closed is null ? null : Formats.Format(Formats.PatcherInactive, closed);

    /// <summary>What it reads in game and writes on export, a line each.</summary>
    public IReadOnlyList<string> Parts { get; } = parts ?? [];

    public string SuggestsName { get; } = Formats.Format(Formats.PatcherSuggestionsName, patcher.Patcher.Manifest.Name);

    public bool Enabled
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = enabled;

    public bool Suggests
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = suggests;
}
