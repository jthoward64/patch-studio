// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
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
    /// <param name="editorIds">Every keyword's lowercase editor ID with the keyword, in order, for partial strings.</param>
    public static IReadOnlyList<KidNode> Of(IReadOnlyList<KidLine> lines, IReadOnlyList<(string EditorId, KidKeyword Keyword)> editorIds)
    {
        // lines of one keyword sit at its first appearance (KeywordData.h:207-211)
        var nodes = lines.GroupBy(l => l.Keyword).Select(g => new KidNode(g.Key, [.. g])).ToList();
        var distributed = nodes.Select(n => n.Keyword).ToHashSet();
        var partials = new Dictionary<string, KidKeyword?>(StringComparer.Ordinal);
        KidKeyword? FirstHolding(string needle)
        {
            if (!partials.TryGetValue(needle, out var found))
            {
                partials[needle] = found = editorIds.FirstOrDefault(e => e.EditorId.Contains(needle, StringComparison.Ordinal)).Keyword;
            }
            return found;
        }
        var dependencies = nodes.ToDictionary(
            n => n.Keyword,
            n => n.Lines.SelectMany(l => l.References.Concat(l.Partials.Select(FirstHolding).OfType<KidKeyword>()))
                .Where(k => k != n.Keyword && distributed.Contains(k))
                .ToHashSet());
        var byKeyword = nodes.ToDictionary(n => n.Keyword);
        return [.. DependencyOrder.Of([.. nodes.Select(n => n.Keyword)], k => dependencies[k]).Select(k => byKeyword[k])];
    }

    /// <summary>Every keyword's lowercase editor ID, loaded and created, in ordinal order.</summary>
    public static IReadOnlyList<(string EditorId, KidKeyword Keyword)> EditorIds(IModlistContext modlist, IReadOnlyDictionary<string, string> created) =>
    [
        .. modlist.Keywords.Select(k => (EditorId: AsciiText.Lower(modlist.KeywordEditorId(k) ?? ""), Keyword: new KidKeyword(k, null)))
            .Concat(created.Select(c => (EditorId: c.Key, Keyword: new KidKeyword(null, c.Value))))
            .Where(e => e.EditorId.Length > 0)
            .OrderBy(e => e.EditorId, StringComparer.Ordinal),
    ];
}
