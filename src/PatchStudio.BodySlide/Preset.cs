// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.BodySlide;

/// <summary>A body shape: slider values by name.</summary>
/// <param name="Name">Its name, which presets in several files can share.</param>
/// <param name="File">The file that holds it, under <c>SliderPresets</c>, with forward slashes.</param>
/// <param name="Groups">The outfit groups it is meant for.</param>
/// <param name="Sliders">Its values.</param>
public sealed record Preset(string Name, string File, IReadOnlyList<string> Groups, IReadOnlyDictionary<string, SliderValue> Sliders);

/// <summary>What a preset sets a slider to, in percent; null for an end it leaves alone.</summary>
/// <param name="Small">At the lowest weight.</param>
/// <param name="Big">At the highest weight.</param>
public readonly record struct SliderValue(float? Small, float? Big);
