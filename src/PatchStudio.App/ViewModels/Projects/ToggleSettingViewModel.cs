// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>An on or off setting.</summary>
internal sealed class ToggleSettingViewModel(ToggleSetting setting) : RecipeSettingViewModel(setting)
{
    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = setting.Default;

    public override object Value => IsOn;
}
