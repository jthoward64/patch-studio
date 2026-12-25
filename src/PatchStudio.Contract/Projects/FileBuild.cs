// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Projects;

/// <summary>How a layer's files are built into the exported mod, which holds the only copy of them.</summary>
public enum FileBuild
{
    /// <summary>It has none there.</summary>
    None,

    /// <summary>Each for itself.</summary>
    Apart,

    /// <summary>All by one run, so they count only together.</summary>
    Together,
}
