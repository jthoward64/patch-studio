// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>A direction from a point on a region's bone.</summary>
/// <param name="Azimuth">Degrees around the bone from the body's front, turning toward its left; toward up for a bone running sideways (shoulders, upper arms). For a bone running forward (breasts), degrees from straight along it, turning toward the body's left.</param>
/// <param name="Elevation">Degrees tilted along the region: toward the head for an upright region (90 straight up, -90 straight down), toward the hand for a sideways one, toward the head for a forward one.</param>
public sealed record Aim(float Azimuth = 0, float Elevation = 0);
