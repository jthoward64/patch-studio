// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>A point on a region's bone.</summary>
/// <param name="Region">The region.</param>
/// <param name="Along">0 at the bone the region starts from, 1 at the one it runs to.</param>
public sealed record BodyPoint(BodyRegion Region, float Along = 0.5f) : MeshShapeOrigin;
