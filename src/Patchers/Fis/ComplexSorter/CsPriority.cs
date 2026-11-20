// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Where a plugin's rule section runs among the others.</summary>
internal enum CsPriority
{
    BeforeAll,

    /// <summary>Rules for one mod's items, after <see cref="BeforeAll"/>.</summary>
    Mod,

    BeforeMain,
    Main,

    /// <summary>Run after a tag is found, and may change it.</summary>
    AfterMatch,
}
