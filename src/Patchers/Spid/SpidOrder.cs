// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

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
        var nodes = lines.GroupBy(l => ((AddKeyword)l.Change).Keyword)
            .Select((g, i) => (Node: new SpidKeywordNode(EditorId(g.Key, modlist), g.Key, [.. g]), First: i))
            .ToList();
        // an exact string names a keyword in exact case; a partial one the first whose editor ID holds it in any case
        var byId = nodes.GroupBy(n => n.Node.EditorId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Node, StringComparer.Ordinal);
        SpidKeywordNode? Holding(string part) => nodes.FirstOrDefault(n => n.Node.EditorId.Contains(part, StringComparison.OrdinalIgnoreCase)).Node;
        var dependencies = nodes.ToDictionary(
            n => n.Node,
            n => n.Node.Lines.SelectMany(l => l.Entry.Strings.All.Concat(l.Entry.Strings.Not).Concat(l.Entry.Strings.Match).Select(s => byId.GetValueOrDefault(s))
                    .Concat(l.Entry.Strings.Any.Select(Holding)))
                .OfType<SpidKeywordNode>()
                .Where(d => d != n.Node)
                .ToHashSet());
        var sorted = nodes.OrderBy(n => dependencies[n.Node].Count).ThenBy(n => n.First).Select(n => n.Node).ToList();
        var done = new HashSet<SpidKeywordNode>();
        var visiting = new HashSet<SpidKeywordNode>();
        var order = new List<SpidKeywordNode>();
        // depth first, dependencies first; an edge back into the path is a cycle and dropped
        void Visit(SpidKeywordNode node)
        {
            if (done.Contains(node) || !visiting.Add(node))
            {
                return;
            }
            foreach (var dependency in sorted.Where(dependencies[node].Contains))
            {
                Visit(dependency);
            }
            visiting.Remove(node);
            done.Add(node);
            order.Add(node);
        }
        foreach (var node in sorted)
        {
            Visit(node);
        }
        return order;
    }

    /// <summary>A keyword's editor ID: a loaded one's own, a created one's as written.</summary>
    public static string EditorId(KeywordRef keyword, IModlistContext modlist) => keyword switch
    {
        KeywordForm form => modlist.KeywordEditorId(form.FormKey) ?? "",
        RuntimeKeyword runtime => runtime.EditorId,
        _ => "",
    };
}
