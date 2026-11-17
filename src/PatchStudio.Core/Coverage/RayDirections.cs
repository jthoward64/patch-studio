// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Coverage;

/// <summary>Which ways rays leave a region's bones.</summary>
public abstract record RayDirections;

/// <summary>Rays square to the region's bone, at even angles around it.</summary>
/// <param name="Count">How many directions.</param>
/// <param name="From">The first angle, in degrees around the bone from the body's front, turning toward its left.</param>
/// <param name="To">The last angle; equal to <paramref name="From"/> plus 360 for a full turn.</param>
public sealed record Around(int Count, float From = 0, float To = 360) : RayDirections;

/// <summary>Rays leaning out from straight down, at even angles around: what is seen from below.</summary>
/// <param name="Degrees">How far each leans from straight down.</param>
/// <param name="Count">How many directions around.</param>
public sealed record DownLeaning(float Degrees, int Count) : RayDirections;
