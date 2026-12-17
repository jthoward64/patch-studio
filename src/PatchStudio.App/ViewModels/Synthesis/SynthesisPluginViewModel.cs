// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>A plugin a setting can name.</summary>
/// <param name="Plugin">The plugin; null for none.</param>
/// <param name="Label">What the user sees.</param>
internal sealed record PluginChoice(ModKey? Plugin, string Label);

/// <summary>A plugin in a patcher's settings, picked from the load order.</summary>
/// <param name="choices">The plugins to pick from.</param>
/// <param name="selected">The one held.</param>
/// <param name="label">What the user sees.</param>
/// <param name="description">What it changes; null for none.</param>
internal sealed class SynthesisPluginViewModel(IReadOnlyList<PluginChoice> choices, PluginChoice selected, string label, string? description)
    : SettingRowViewModel(label, description)
{
    public IReadOnlyList<PluginChoice> Choices => choices;

    public PluginChoice Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = selected;
}
