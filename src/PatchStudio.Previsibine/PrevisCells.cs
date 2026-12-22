// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>Which cells a previs layer builds.</summary>
public enum PrevisCells
{
    /// <summary>Every cell of the load order.</summary>
    All,

    /// <summary>The cells the project's layers below change, the cell record or its references.</summary>
    Project,

    /// <summary>The cells whose precombined meshes the load order breaks, as the Health check finds them.</summary>
    Broken,
}
