// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>Sheer cloth a ray passed through: blended, with something showing through it where it was met.</summary>
/// <param name="Distance">How far along the ray it is.</param>
/// <param name="Alpha">Its transparency there.</param>
public readonly record struct SheerLayer(float Distance, HitAlpha Alpha);
