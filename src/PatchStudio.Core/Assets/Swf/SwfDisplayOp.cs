// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A change to a timeline's display list.</summary>
internal closed record SwfDisplayOp
{
    public abstract int Depth { get; init; }
}

/// <summary>
/// PlaceObject: a new character at the depth, or with <paramref name="Move"/> a change to the one there. <paramref name="ClipDepth"/> is set
/// when the character masks the depths up to it instead of being drawn.
/// </summary>
internal sealed record SwfPlace(int Depth, bool Move, ushort? Character, Matrix3x2? Matrix, SwfColorTransform? ColorTransform, int? ClipDepth) : SwfDisplayOp;

internal sealed record SwfRemove(int Depth) : SwfDisplayOp;
