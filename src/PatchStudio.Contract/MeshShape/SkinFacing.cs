// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>Which ways skin faces, as the body stands: out and in are away from and toward its middle.</summary>
[Flags]
public enum SkinFacing
{
    /// <summary>Forward.</summary>
    Front = 1,

    /// <summary>Backward.</summary>
    Back = 2,

    /// <summary>Away from the body's middle.</summary>
    Out = 4,

    /// <summary>Toward the body's middle.</summary>
    In = 8,

    /// <summary>Upward.</summary>
    Up = 16,

    /// <summary>Downward.</summary>
    Down = 32,

    /// <summary>Every way.</summary>
    Any = Front | Back | Out | In | Up | Down,
}
