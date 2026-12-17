// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Contract.MeshShape;

/// <param name="Origin">Where it starts, on a bone.</param>
/// <param name="Direction">Which way it goes; unit length.</param>
/// <param name="MinDistance">Hits nearer than this are ignored.</param>
/// <param name="MaxDistance">Hits further than this are ignored.</param>
/// <param name="PastSkin">Cloth less than this beyond where it first crosses the skin is passed; 0 to meet all.</param>
public readonly record struct MeshShapeRay(Vector3 Origin, Vector3 Direction, float MinDistance, float MaxDistance, float PastSkin = 0);
