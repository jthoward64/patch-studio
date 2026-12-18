// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls.Primitives;

namespace PatchStudio.Views.Controls;

/// <summary>One choice of a <see cref="SegmentedSwitch"/>, pressed while the switch's value is its own.</summary>
internal sealed class Segment : ToggleButton
{
    public static readonly StyledProperty<object?> ValueProperty = AvaloniaProperty.Register<Segment, object?>(nameof(Value));

    /// <summary>What the switch's value becomes when this is clicked.</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(ToggleButton);

    // the switch presses it, so clicking the chosen one leaves it chosen
    protected override void Toggle()
    {
    }
}
