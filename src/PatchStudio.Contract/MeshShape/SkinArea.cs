// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>
/// Skin of the naked body a check's rays start from, at points spread over it by area, each framed on its outward normal so
/// an elevation of 90 casts straight out.
/// </summary>
/// <param name="Part">The part of the body, by the bones its skin is weighted to; the whole body when null.</param>
/// <param name="Facing">Which ways the skin faces.</param>
/// <param name="Side">Which side of the body.</param>
/// <param name="From">How far down the part the area starts: 0 its top, 1 its bottom.</param>
/// <param name="To">How far down the part it ends.</param>
/// <param name="Tip">
/// When given, only the area's skin round its point standing furthest out on each side, within this share of the way to
/// its furthest point from there: a nipple, on a breast's front.
/// </param>
public sealed record SkinArea(BodyPart? Part, SkinFacing Facing = SkinFacing.Any, BodySide Side = BodySide.Both, float From = 0, float To = 1, float? Tip = null) : MeshShapeOrigin;
