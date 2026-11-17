// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Which cloth counts by how much it hides.</summary>
public enum ClothOpacity
{
    /// <summary>Cloth nothing shows through.</summary>
    Opaque,

    /// <summary>Blended or cut-out cloth, as stockings are.</summary>
    SeeThrough,

    /// <summary>Either.</summary>
    Any,
}
