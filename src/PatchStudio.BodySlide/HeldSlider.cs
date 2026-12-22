// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>What a toggle that is on makes of a slider or zap.</summary>
/// <param name="By">The toggle's name.</param>
/// <param name="Value">Where it holds it; null for an end where the toggle is off.</param>
public sealed record HeldSlider(string By, SliderValue Value);
