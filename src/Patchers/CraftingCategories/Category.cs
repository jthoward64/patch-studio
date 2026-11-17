// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.CraftingCategories;

/// <summary>A category within a section, and its keywords.</summary>
internal sealed class Category(string label)
{
    public string Label => label;

    public HashSet<string> Keywords { get; } = [with(StringComparer.OrdinalIgnoreCase)];
}
