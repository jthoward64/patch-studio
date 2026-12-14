// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A setting taking a number within bounds.</summary>
internal sealed class NumberSettingViewModel(NumberSetting setting) : RecipeSettingViewModel(setting)
{
    public decimal Minimum => (decimal)setting.Minimum;

    public decimal Maximum => (decimal)setting.Maximum;

    // NumericUpDown edits a nullable decimal; cleared, it keeps the last number
    public decimal? Number
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value is { } number ? Math.Clamp(number, Minimum, Maximum) : field);
    } = (decimal)setting.Default;

    public override object Value => (double)Number!.Value;
}
