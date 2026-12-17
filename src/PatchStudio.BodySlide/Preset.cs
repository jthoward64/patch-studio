// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>A body shape: slider values by name.</summary>
/// <param name="Id">Which it is.</param>
/// <param name="Groups">The outfit groups it is meant for.</param>
/// <param name="Sliders">Its values.</param>
public sealed record Preset(PresetId Id, IReadOnlyList<string> Groups, IReadOnlyDictionary<string, SliderValue> Sliders)
{
    /// <summary>The outfit's own shape, where no preset is chosen.</summary>
    public static Preset None { get; } = new(new PresetId("", ""), [], new Dictionary<string, SliderValue>());
}
