// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A character on a display list, at its depth.</summary>
internal sealed record SwfPlacement(ushort Character, Matrix3x2 Matrix, SwfColorTransform ColorTransform, bool IsMask);
