// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>Entry point of a patcher assembly. Implementations need a public parameterless constructor.</summary>
public interface IPatcher
{
    /// <summary>Identity and compatibility of this patcher.</summary>
    PatcherManifest Manifest { get; }
}
