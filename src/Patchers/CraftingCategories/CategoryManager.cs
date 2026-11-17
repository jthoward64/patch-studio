// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.CraftingCategories;

/// <summary>Sections and categories as <c>CategoryManager.cpp</c> builds and assigns them.</summary>
/// <remarks>
/// Sections and categories keep the order they were first named and are tried last to first. Keyword sets ignore case.
/// <c>std::set::merge</c> leaves behind only keywords the set already had, so only those are taken from the section
/// or category that held them before.
/// </remarks>
internal sealed class CategoryManager
{
    public const string AllLabel = "$ALL";
    public const string MiscLabel = "$MISC";
    public const string OtherLabel = "$Other";

    private readonly List<Section> _sections = [];
    private readonly Dictionary<string, Section> _byLabel = [with(StringComparer.Ordinal)];

    // a plain std::map, so unlike the keyword sets it respects case
    private readonly Dictionary<string, Section> _sectionKeywords = [with(StringComparer.Ordinal)];

    public CategoryManager()
    {
        var misc = Get("");
        misc.Label = MiscLabel;
        misc.Priority = 200;
    }

    /// <remarks>Section icons are not read: the preview does not show them, and the all and misc entries set only icons.</remarks>
    public void AddSection(string label, int priority, IReadOnlyCollection<string> keywords)
    {
        if (label is AllLabel or MiscLabel)
        {
            return;
        }
        var section = Get(label);
        section.Label = label;
        if (priority >= 0)
        {
            section.Priority = priority;
        }
        foreach (var keyword in Merge(section.Keywords, keywords))
        {
            if (_sectionKeywords.TryGetValue(keyword, out var previous))
            {
                previous.Keywords.Remove(keyword);
            }
            _sectionKeywords[keyword] = section;
        }
    }

    public void AddCategory(string label, string sectionLabel, IReadOnlyCollection<string> keywords)
    {
        var section = Get(sectionLabel);
        if (!section.CategoriesByLabel.TryGetValue(label, out var category))
        {
            category = new Category(label);
            section.Categories.Add(category);
            section.CategoriesByLabel[label] = category;
        }
        foreach (var keyword in Merge(category.Keywords, keywords))
        {
            if (section.CategoryKeywords.TryGetValue(keyword, out var previous))
            {
                previous.Keywords.Remove(keyword);
            }
            section.CategoryKeywords[keyword] = category;
        }
    }

    /// <summary>The section and category an item with these keywords is listed under, and the keywords that put it there.</summary>
    public (Section Section, string? SectionKeyword, Category? Category, string? CategoryKeyword) Assign(IReadOnlySet<string> keywords)
    {
        var section = _byLabel[""];
        string? sectionKeyword = null;
        for (var i = _sections.Count - 1; i >= 0; i--)
        {
            if (_sections[i].Keywords.Order(StringComparer.OrdinalIgnoreCase).FirstOrDefault(keywords.Contains) is { } found)
            {
                (section, sectionKeyword) = (_sections[i], found);
                break;
            }
        }
        for (var i = section.Categories.Count - 1; i >= 0; i--)
        {
            if (section.Categories[i].Keywords.Order(StringComparer.OrdinalIgnoreCase).FirstOrDefault(keywords.Contains) is { } found)
            {
                return (section, sectionKeyword, section.Categories[i], found);
            }
        }
        return (section, sectionKeyword, null, null);
    }

    // std::set::merge: moves in what the set lacks and returns what it already had
    private static List<string> Merge(HashSet<string> into, IReadOnlyCollection<string> keywords)
    {
        var distinct = new HashSet<string>(keywords, StringComparer.OrdinalIgnoreCase);
        var had = distinct.Where(into.Contains).ToList();
        into.UnionWith(distinct);
        return had;
    }

    // operator[] adds a default section the first time a label is named
    private Section Get(string label)
    {
        if (!_byLabel.TryGetValue(label, out var section))
        {
            section = new Section();
            _sections.Add(section);
            _byLabel[label] = section;
        }
        return section;
    }

    internal sealed class Section
    {
        public string Label { get; set; } = "";

        public int Priority { get; set; } = 50;

        public HashSet<string> Keywords { get; } = [with(StringComparer.OrdinalIgnoreCase)];

        public List<Category> Categories { get; } = [];

        public Dictionary<string, Category> CategoriesByLabel { get; } = [with(StringComparer.Ordinal)];

        public Dictionary<string, Category> CategoryKeywords { get; } = [with(StringComparer.OrdinalIgnoreCase)];
    }

    internal sealed class Category(string label)
    {
        public string Label => label;

        public HashSet<string> Keywords { get; } = [with(StringComparer.OrdinalIgnoreCase)];
    }
}
