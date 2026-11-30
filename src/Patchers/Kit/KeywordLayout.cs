// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Layout;

namespace PatchStudio.Patchers.Kit;

/// <summary>Keyword Traits laid out by category, then by region and section within one, in the order each first appears.</summary>
public static class KeywordLayout
{
    /// <summary>Above this many, keywords a record can take any number of are a list rather than checkboxes.</summary>
    public const int ListAbove = 8;

    /// <inheritdoc cref="Build(IEnumerable{TraitInfo}, IReadOnlySet{string}?, IReadOnlySet{string}?, Func{string, string?, string?}?)"/>
    public static TraitNode Build(IEnumerable<ITrait> traits, IReadOnlySet<string>? warn = null, IReadOnlySet<string>? advanced = null, Func<string, string?, string?>? help = null) =>
        Build(traits.Select(t => t.Info), warn, advanced, help);

    /// <summary>
    /// A select for each exclusive group, then a list or checkboxes for the other keywords, per section of a category. A category is a
    /// card, or with regions a heading over a card per region; categories in <paramref name="advanced"/> go last, folded away.
    /// </summary>
    /// <param name="traits">The Traits, in the order their categories should show; one listed again under another category shows in both.</param>
    /// <param name="warn">Categories that warn when the project takes away a keyword the records' plugins gave.</param>
    /// <param name="advanced">Categories rarely changed.</param>
    /// <param name="help">Help shown under a category, given a null section, or under one of its sections; null for none.</param>
    public static TraitNode Build(IEnumerable<TraitInfo> traits, IReadOnlySet<string>? warn = null, IReadOnlySet<string>? advanced = null, Func<string, string?, string?>? help = null)
    {
        help ??= (_, _) => null;
        var categories = traits.GroupBy(t => t.Category ?? "").Select(g => (Name: g.Key, Node: Category(g.Key, [.. g], warn?.Contains(g.Key) ?? false, help))).ToList();
        var shown = categories.Where(c => !(advanced?.Contains(c.Name) ?? false)).Select(c => c.Node).ToList();
        var folded = categories.Where(c => advanced?.Contains(c.Name) ?? false).Select(c => c.Node).ToList();
        if (folded.Count > 0)
        {
            shown.Add(new TraitSection(Strings.SectionAdvanced, folded, Collapsed: true));
        }
        return new TraitSection(null, shown);
    }

    // a card per region, under the category's heading, or the category as one card
    private static TraitSection Category(string name, List<TraitInfo> traits, bool warns, Func<string, string?, string?> help)
    {
        if (traits.Any(t => t.Region is not null))
        {
            return new TraitSection(name, [.. traits.GroupBy(t => t.Region ?? BodyRegions.Other).Select(r => Card(r.Key, name, [.. r], warns, help))])
            {
                Help = help(name, null),
            };
        }
        if (traits.Any(t => t.Section is not null))
        {
            return Card(name, name, traits, warns, help) with { Help = help(name, null) };
        }
        return new TraitSection(name, Nodes(null, traits, warns, null), Card: true) { Help = help(name, null) };
    }

    // a section alone in a card of its name goes unlabelled
    private static TraitSection Card(string title, string category, List<TraitInfo> traits, bool warns, Func<string, string?, string?> help)
    {
        var sections = traits.GroupBy(t => t.Section).ToList();
        return new TraitSection(
            title,
            [.. sections.SelectMany(s => Nodes(sections is [_] && s.Key == title ? null : s.Key, [.. s], warns, s.Key is null ? null : help(category, s.Key)))],
            Card: true);
    }

    // the first node takes the label and the help; a lone select takes up to ListAbove other keywords as its toggles
    private static List<TraitNode> Nodes(string? label, List<TraitInfo> traits, bool warns, string? help)
    {
        var nodes = new List<TraitNode>();
        var groups = traits.Where(t => t.ExclusiveGroup is not null).GroupBy(t => t.ExclusiveGroup).ToList();
        var rest = traits.Where(t => t.ExclusiveGroup is null).Select(t => t.Name).ToList();
        if (groups is [var only] && rest.Count is > 0 and <= ListAbove)
        {
            return [new TraitSelect(label, [.. only.Select(t => t.Name)], WarnOnReplace: warns, Toggles: rest) { Help = help }];
        }
        foreach (var group in groups)
        {
            nodes.Add(new TraitSelect(nodes.Count == 0 ? label : null, [.. group.Select(t => t.Name)], WarnOnReplace: warns));
        }
        if (rest.Count > ListAbove)
        {
            nodes.Add(new TraitList(nodes.Count == 0 ? label : null, rest, warns));
        }
        else if (rest.Count > 0)
        {
            nodes.Add(new TraitCheckboxes(nodes.Count == 0 ? label : null, rest));
        }
        if (nodes is [var first, ..])
        {
            nodes[0] = first with { Help = help };
        }
        return nodes;
    }
}
