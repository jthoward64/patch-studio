// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>What a BodySlide slider is set to, in percent; null for an end left alone.</summary>
/// <param name="Small">At the lowest weight.</param>
/// <param name="Big">At the highest weight.</param>
public readonly record struct SliderValue(float? Small, float? Big)
{
    /// <summary>This value, with the other's for an end it leaves alone.</summary>
    public SliderValue Over(SliderValue other) => new(Small ?? other.Small, Big ?? other.Big);
}
