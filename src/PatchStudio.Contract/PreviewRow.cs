// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <param name="Label">What is shown, such as "Material".</param>
/// <param name="Value">How the mod shows it.</param>
/// <param name="Source">What decides the value, such as the keyword it was read from.</param>
public sealed record PreviewRow(string Label, string Value, string? Source = null)
{
    /// <summary>An icon that shows the value.</summary>
    public PreviewIcon? Icon { get; init; }
}
