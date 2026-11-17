// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Coverage;

/// <summary>Rays cast from a region's bones to see what of an armor they meet.</summary>
/// <param name="Region">Where the rays start.</param>
/// <param name="Directions">Which ways they go.</param>
/// <param name="Points">How many points along the region's bone they start from: the centres of that many equal sections.</param>
/// <param name="MinDistance">Hits nearer than this are ignored: inside the body, where an armor's lining can sit near the bone.</param>
/// <param name="MaxDistance">Hits further than this are ignored.</param>
public sealed record CoverageCheck(BodyRegion Region, RayDirections Directions, int Points = 3, float MinDistance = 3, float MaxDistance = 40);
