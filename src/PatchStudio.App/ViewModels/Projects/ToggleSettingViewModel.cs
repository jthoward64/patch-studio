// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An on or off setting.</summary>
/// <param name="setting">The setting.</param>
/// <param name="remembered">The value it was last run with, as text; null for its default.</param>
internal sealed class ToggleSettingViewModel(ToggleSetting setting, string? remembered = null) : RecipeSettingViewModel(setting)
{
    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = bool.TryParse(remembered, out var on) ? on : setting.Default;

    public override object Value => IsOn;
}
