// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>The value of a match that names no value, such as an enum's <c>Other</c>; it matches null or undefined.</summary>
internal sealed class Undefined
{
    public static readonly Undefined Value = new();
}
