// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>One keyword KID distributes to a record type, with its lines in the order KID tries them.</summary>
/// <param name="Keyword">The keyword.</param>
/// <param name="Lines">Its lines; the first to match adds it.</param>
internal sealed record KidNode(KidKeyword Keyword, IReadOnlyList<KidLine> Lines);

/// <summary>The order KID distributes one record type's keywords in: dependencies first (KeywordDependencies.h, DependencyResolver.h).</summary>
internal static class KidOrder
{
    /// <param name="lines">The type's lines, in the order KID meets them.</param>
    /// <param name="editorIds">Every keyword's lowercase editor ID, for partial strings.</param>
    public static IReadOnlyList<KidNode> Of(IReadOnlyList<KidLine> lines, KidEditorIds editorIds)
    {
        // lines of one keyword sit at its first appearance (KeywordData.h:207-211)
        var nodes = lines.GroupBy(l => l.Keyword).Select(g => new KidNode(g.Key, [.. g])).ToList();
        var byKeyword = nodes.ToDictionary(n => n.Keyword);
        return [.. DependencyOrder.Of([.. nodes.Select(n => n.Keyword)], Dependencies(nodes, editorIds)).Select(k => byKeyword[k])];
    }

    // exact entries in AND groups, exact ones alone, then partial strings alike (KeywordDependencies.h:156-175)
    private static readonly (bool Partial, bool Grouped)[] Passes = [(false, true), (false, false), (true, true), (true, false)];

    private static IEnumerable<(KidKeyword Item, KidKeyword On)> Dependencies(List<KidNode> nodes, KidEditorIds editorIds)
    {
        foreach (var pass in Passes)
        {
            foreach (var line in nodes.SelectMany(n => n.Lines))
            {
                // an exclusion is tried first where any entry may match, last where all must (BaseFilters.h GetFilterCost)
                foreach (var mention in line.Mentions.Where(m => (m.Partial is not null, m.Group > 0) == pass).OrderBy(m => m.Group).ThenBy(m => m.Negated == (m.Group > 0)))
                {
                    if ((mention.Partial is { } partial ? editorIds.FirstHolding(partial) : mention.Keyword) is { } on)
                    {
                        yield return (line.Keyword, on);
                    }
                }
            }
        }
    }
}
