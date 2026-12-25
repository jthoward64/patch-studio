// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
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
        // loaded keywords, then those SPID creates; of one name the last, in the first's place, as its map holds them
        var named = Loaded(modlist).Select(k => (EditorId: modlist.KeywordEditorId(k)!, Keyword: (KeywordRef)new KeywordForm(k)))
            .Concat(nodes.Select(n => n.Keyword).OfType<RuntimeKeyword>().Select(k => (k.EditorId, Keyword: (KeywordRef)k)))
            .GroupBy(k => k.EditorId, StringComparer.Ordinal)
            .Select(g => (EditorId: g.Key, g.Last().Keyword))
            .ToList();
        var exact = named.ToDictionary(k => k.EditorId, k => k.Keyword, StringComparer.Ordinal);
        var partial = new Lazy<FirstHolding<KeywordRef>>(() => new([.. named.Select(k => (AsciiText.Lower(k.EditorId), k.Keyword))]));
        // an exact string names a keyword in exact case; a partial one the first whose editor ID holds it in any case
        IEnumerable<KeywordRef?> Named(SpidStrings strings) => strings.All.Concat(strings.Not).Concat(strings.Match).Select(exact.GetValueOrDefault)
            .Concat(strings.Any.Select(s => partial.Value.Of(AsciiText.Lower(s))));
        var dependencies = lines.SelectMany(l => Named(l.Entry.Strings).OfType<KeywordRef>().Select(on => (Item: ((AddKeyword)l.Change).Keyword, On: on)));
        var byKeyword = nodes.ToDictionary(n => n.Keyword);
        return [.. DependencyOrder.Of([.. nodes.Select(n => n.Keyword)], dependencies).Select(k => byKeyword[k])];
    }

    // plugin by plugin, as the game loads them
    private static IEnumerable<FormKey> Loaded(IModlistContext modlist)
    {
        var order = modlist.LoadOrder.Index().ToDictionary(p => p.Item, p => p.Index);
        return modlist.Keywords.OrderBy(k => order.GetValueOrDefault(k.ModKey, int.MaxValue));
    }

    /// <summary>A keyword's editor ID: a loaded one's own, a created one's as written.</summary>
    public static string EditorId(KeywordRef keyword, IModlistContext modlist) => modlist.KeywordEditorId(keyword) ?? "";
}
