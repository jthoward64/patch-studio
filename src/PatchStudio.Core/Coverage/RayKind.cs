// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Coverage;

/// <summary>What a coverage ray met.</summary>
public enum RayKind
{
    /// <summary>Opaque cloth.</summary>
    Blocked,

    /// <summary>Blended or cut-out cloth, see-through where it was hit.</summary>
    SeeThrough,

    /// <summary>Nothing within range.</summary>
    Open,
}
