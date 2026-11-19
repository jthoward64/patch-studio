// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Layout;

namespace PatchStudio.Patchers.Kit;

/// <summary>Keyword Traits laid out by category, in the order categories first appear.</summary>
public static class KeywordLayout
{
    /// <summary>Above this many, keywords a record can take any number of are a list rather than checkboxes.</summary>
    public const int ListAbove = 8;

    /// <summary>
    /// A select for each exclusive group, then a list or checkboxes for the category's other keywords; categories in
    /// <paramref name="advanced"/> go last, folded away.
    /// </summary>
    /// <param name="traits">The Traits, in the order their categories should show.</param>
    /// <param name="warn">Categories that warn when the project takes away a keyword the records' plugins gave.</param>
    /// <param name="advanced">Categories rarely changed.</param>
    public static TraitNode Build(IEnumerable<ITrait> traits, IReadOnlySet<string>? warn = null, IReadOnlySet<string>? advanced = null)
    {
        var categories = traits.GroupBy(t => t.Info.Category ?? "").Select(g => (Name: g.Key, Node: Category(g.Key, [.. g], warn?.Contains(g.Key) ?? false))).ToList();
        var shown = categories.Where(c => !(advanced?.Contains(c.Name) ?? false)).Select(c => c.Node).ToList();
        var folded = categories.Where(c => advanced?.Contains(c.Name) ?? false).Select(c => c.Node).ToList();
        if (folded.Count > 0)
        {
            shown.Add(new TraitSection(Strings.SectionAdvanced, folded, Collapsed: true));
        }
        return new TraitSection(null, shown);
    }

    private static TraitNode Category(string name, List<ITrait> traits, bool warns)
    {
        var nodes = new List<TraitNode>();
        foreach (var group in traits.Where(t => t.Info.ExclusiveGroup is not null).GroupBy(t => t.Info.ExclusiveGroup))
        {
            nodes.Add(new TraitSelect(nodes.Count == 0 ? name : null, [.. group.Select(t => t.Info.Name)], WarnOnReplace: warns));
        }
        var rest = traits.Where(t => t.Info.ExclusiveGroup is null).Select(t => t.Info.Name).ToList();
        if (rest.Count > ListAbove)
        {
            nodes.Add(new TraitList(nodes.Count == 0 ? name : null, rest, warns));
        }
        else if (rest.Count > 0)
        {
            nodes.Add(new TraitCheckboxes(nodes.Count == 0 ? name : null, rest));
        }
        return nodes is [var only] ? only : new TraitSection(null, nodes);
    }
}
