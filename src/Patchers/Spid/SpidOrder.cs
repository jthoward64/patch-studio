// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>One keyword SPID distributes, with its lines in the order SPID tries them.</summary>
internal sealed record SpidKeywordNode(string EditorId, KeywordRef Keyword, IReadOnlyList<SpidResolved> Lines);

/// <summary>The order SPID distributes keywords in: dependencies first (KeywordDependencies.cpp:64-162, DependencyResolver.h).</summary>
internal static class SpidOrder
{
    /// <param name="lines">The keyword lines, in the order SPID lists them.</param>
    /// <param name="modlist">Names loaded keywords.</param>
    public static IReadOnlyList<SpidKeywordNode> Of(IReadOnlyList<SpidResolved> lines, IModlistContext modlist)
    {
        var nodes = lines.GroupBy(l => ((AddKeyword)l.Change).Keyword).Select(g => new SpidKeywordNode(EditorId(g.Key, modlist), g.Key, [.. g])).ToList();
        // an exact string names a keyword in exact case; a partial one the first whose editor ID holds it in any case
        var byId = nodes.GroupBy(n => n.EditorId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        SpidKeywordNode? Holding(string part) => nodes.FirstOrDefault(n => n.EditorId.Contains(part, StringComparison.OrdinalIgnoreCase));
        var dependencies = nodes.ToDictionary(
            n => n,
            n => n.Lines.SelectMany(l => l.Entry.Strings.All.Concat(l.Entry.Strings.Not).Concat(l.Entry.Strings.Match).Select(s => byId.GetValueOrDefault(s))
                    .Concat(l.Entry.Strings.Any.Select(Holding)))
                .OfType<SpidKeywordNode>()
                .Where(d => d != n)
                .ToHashSet());
        return DependencyOrder.Of(nodes, n => dependencies[n]);
    }

    /// <summary>A keyword's editor ID: a loaded one's own, a created one's as written.</summary>
    public static string EditorId(KeywordRef keyword, IModlistContext modlist) => modlist.KeywordEditorId(keyword) ?? "";
}
