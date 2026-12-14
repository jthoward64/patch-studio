// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A setting taking a number within bounds.</summary>
/// <param name="setting">The setting.</param>
/// <param name="remembered">The number it was last run with, as invariant text; null for its default.</param>
internal sealed class NumberSettingViewModel(NumberSetting setting, string? remembered = null) : RecipeSettingViewModel(setting)
{
    public decimal Minimum => (decimal)setting.Minimum;

    public decimal Maximum => (decimal)setting.Maximum;

    // NumericUpDown edits a nullable decimal; cleared, it keeps the last number
    public decimal? Number
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value is { } number ? Math.Clamp(number, Minimum, Maximum) : field);
    } = Math.Clamp(
        double.TryParse(remembered, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) ? (decimal)number : (decimal)setting.Default,
        (decimal)setting.Minimum, (decimal)setting.Maximum);

    public override object Value => (double)Number!.Value;
}
