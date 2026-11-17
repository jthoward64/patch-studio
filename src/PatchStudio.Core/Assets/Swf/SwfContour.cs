// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Connected segments from <paramref name="Start"/>; a fill's contours are closed.</summary>
public sealed record SwfContour(Vector2 Start, IReadOnlyList<SwfSegment> Segments);
