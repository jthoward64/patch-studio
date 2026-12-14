// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>What a Complex Sorter action changes on a record.</summary>
internal enum CsEditKind
{
    Keyword,
    AttachParentSlot,
    Link,
}
