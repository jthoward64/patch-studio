// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>Which side of the body: its left is -x.</summary>
public enum BodySide
{
    /// <summary>Both sides.</summary>
    Both,

    /// <summary>The body's left.</summary>
    Left,

    /// <summary>The body's right.</summary>
    Right,

    /// <summary>Near the body's middle: within a quarter of the part's half-width of it.</summary>
    Middle,
}
