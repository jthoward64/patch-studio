// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>A slider of an outfit the user can move.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Value">Where it is unless a preset or the user says otherwise, at both ends.</param>
public sealed record Slider(string Name, SliderValue Value);
