// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.BodySlide;

/// <summary>A part of an outfit that can be taken away.</summary>
/// <param name="Name">Its name.</param>
/// <param name="On">Whether it is taken away unless a preset or the user says otherwise.</param>
public sealed record Zap(string Name, bool On)
{
    /// <summary>Whether it is taken away where its slider is below 100 rather than above 0.</summary>
    public bool Inverted { get; init; }

    /// <param name="name">Its name.</param>
    /// <param name="value">Where its slider is, in percent.</param>
    /// <param name="inverted">As <see cref="Inverted"/>.</param>
    public static Zap Of(string name, float value, bool inverted) => new(name, OnAt(value, inverted)) { Inverted = inverted };

    /// <returns>Whether it is taken away with its slider there, in percent.</returns>
    public bool IsOnAt(float value) => OnAt(value, Inverted);

    /// <returns>Whether a preset takes it away.</returns>
    public bool IsOn(Preset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        return preset.Sliders.GetValueOrDefault(Name).Big is { } set ? IsOnAt(set) : On;
    }

    private static bool OnAt(float value, bool inverted) => inverted ? value < 100 : value > 0;
}
