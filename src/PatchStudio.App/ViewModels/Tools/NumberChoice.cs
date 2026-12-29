// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Tools;

/// <summary>A number to choose.</summary>
/// <param name="Value">What it stands for.</param>
/// <param name="Name">What it is called.</param>
internal sealed record NumberChoice(double Value, string Name)
{
    /// <summary>The one nearest a value.</summary>
    public static NumberChoice Nearest(IReadOnlyList<NumberChoice> choices, double value) => choices.MinBy(c => Math.Abs(c.Value - value))!;
}
