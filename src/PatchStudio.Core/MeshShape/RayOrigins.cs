// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.MeshShape;

/// <summary>Where a check's rays start on the wearer.</summary>
/// <param name="Starts">The points the rays are cast from, each with the axis its aim is framed on: the direction its region runs.</param>
/// <param name="Inset">How far back each ray starts behind its point, so cloth at a point on the skin is crossed.</param>
/// <param name="Normal">Whether each axis is a surface's outward normal, along which an elevation of 90 casts whichever way it points.</param>
public sealed record RayOrigins(IReadOnlyList<(Vector3 Point, Vector3 Axis)> Starts, float Inset = 0, bool Normal = false);
