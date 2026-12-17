// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <param name="Check">The check.</param>
/// <param name="Hits">What each of its rays met; null when the skeleton lacks the region's bones.</param>
public sealed record MeshShapeResult(MeshShapeCheck Check, IReadOnlyList<RayHit>? Hits);
