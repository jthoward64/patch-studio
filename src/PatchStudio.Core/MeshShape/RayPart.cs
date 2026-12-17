// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>Mesh shape rays of one kind, as prisms.</summary>
/// <param name="Part">The prisms.</param>
/// <param name="Kind">What the rays met.</param>
/// <param name="Beyond">The short stretch past the cloth a ray met.</param>
public sealed record RayPart(MeshPart Part, RayKind Kind, bool Beyond);
