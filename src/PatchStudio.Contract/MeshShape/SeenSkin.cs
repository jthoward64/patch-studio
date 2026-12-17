// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>
/// The skin drawn while the armor is worn: the armor's own, and the naked body's outside the armor's slots. A check's rays start
/// from points spread over it by area, each framed on its outward normal so an elevation of 90 casts straight out.
/// </summary>
/// <param name="Part">The part of the body, by the bones its skin is weighted to; all of it when null.</param>
public sealed record SeenSkin(BodyPart? Part = null) : MeshShapeOrigin;
