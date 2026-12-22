// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>A slider that is on or off, and holds others while it is on.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Value">As <see cref="Slider"/> has it; on at an end above 0.</param>
/// <param name="Holds">The sliders and zaps it holds, and where, in percent.</param>
public sealed record Toggle(string Name, SliderValue Value, IReadOnlyDictionary<string, float> Holds) : Slider(Name, Value);
