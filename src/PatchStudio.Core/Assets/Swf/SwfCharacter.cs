// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Something a timeline places.</summary>
internal closed record SwfCharacter;

/// <param name="Paths">In the shape's own pixels.</param>
internal sealed record SwfShape(IReadOnlyList<SwfPath> Paths) : SwfCharacter;

internal sealed record SwfSprite(SwfTimeline Timeline) : SwfCharacter;
