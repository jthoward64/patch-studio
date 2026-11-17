// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Coverage;

/// <summary>Where a check's rays start in a skeleton.</summary>
/// <param name="Points">The points the rays are cast from.</param>
/// <param name="Axis">The direction the region runs, which the aim is framed on.</param>
/// <param name="Inset">How far back each ray starts behind its point, so cloth at a point on the skin is crossed.</param>
public sealed record RayOrigins(IReadOnlyList<Vector3> Points, Vector3 Axis, float Inset = 0);
