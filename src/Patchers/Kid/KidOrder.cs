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
        var distributed = nodes.Select(n => n.Keyword).ToHashSet();
        var dependencies = nodes.ToDictionary(
            n => n.Keyword,
            n => n.Lines.SelectMany(l => l.References.Concat(l.Partials.Select(editorIds.FirstHolding).OfType<KidKeyword>()))
                .Where(k => k != n.Keyword && distributed.Contains(k))
                .ToHashSet());
        var byKeyword = nodes.ToDictionary(n => n.Keyword);
        return [.. DependencyOrder.Of([.. nodes.Select(n => n.Keyword)], k => dependencies[k]).Select(k => byKeyword[k])];
    }
}
