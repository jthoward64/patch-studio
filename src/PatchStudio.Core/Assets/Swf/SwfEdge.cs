// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A shape edge in twips, kept exact so that edges meeting at a point can be chained.</summary>
internal readonly record struct SwfEdge((int X, int Y) From, (int X, int Y)? Control, (int X, int Y) To)
{
    public SwfEdge Reversed => new(To, Control, From);
}
