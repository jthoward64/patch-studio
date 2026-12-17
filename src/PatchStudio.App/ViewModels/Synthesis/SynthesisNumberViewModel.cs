// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>A number in a patcher's settings, within what its type holds.</summary>
internal sealed class SynthesisNumberViewModel(ValueNode setting, NumberType type, string label, string? description) : SettingRowViewModel(label, description)
{
    public decimal Minimum => type.Minimum;

    public decimal Maximum => type.Maximum;

    /// <summary>What can be typed: no fraction of a whole number.</summary>
    public NumberStyles Typed => type.Whole ? NumberStyles.Integer : NumberStyles.Float;

    public decimal Increment => type.Whole ? 1 : 0.1m;

    /// <summary>The number it holds, as text, while the field shows none: one the field cannot show, such as a float's largest, or the last before it was cleared.</summary>
    public string? Held => Number is null ? NumberType.Text(setting.Value) : null;

    public decimal? Number
    {
        get;
        set
        {
            var number = value is { } given ? Math.Clamp(type.Whole ? decimal.Truncate(given) : given, Minimum, Maximum) : value;
            if (number == field)
            {
                return;
            }
            if (number is not null || type.Nullable)
            {
                setting.Value = number is { } some ? type.Write(some) : null;
            }
            this.RaiseAndSetIfChanged(ref field, number);
            this.RaisePropertyChanged(nameof(Held));
        }
    } = type.Read(setting.Value);
}
