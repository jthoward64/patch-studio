// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.CraftingCategories;

/// <summary>A crafting menu section: its label, priority, keywords and categories.</summary>
internal sealed class Section
{
    public string Label { get; set; } = "";

    public int Priority { get; set; } = 50;

    public HashSet<string> Keywords { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public List<Category> Categories { get; } = [];

    public Dictionary<string, Category> CategoriesByLabel { get; } = [with(StringComparer.Ordinal)];

    public Dictionary<string, Category> CategoryKeywords { get; } = [with(StringComparer.OrdinalIgnoreCase)];
}
