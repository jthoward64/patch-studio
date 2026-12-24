// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>One record type's keywords in distribution order, found through what their lines require instead of tried one by one.</summary>
internal sealed class KidIndex
{
    private readonly Dictionary<KidKey, int[]> _byKey;
    private readonly SubstringIndex<int> _byText;
    private readonly int[] _scanned;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Mutagen.Bethesda.Plugins.ModKey, KidKey> _plugins = new();

    public KidIndex(IReadOnlyList<KidNode> nodes, IModlistContext modlist)
    {
        Nodes = nodes;
        Rules = [.. nodes.Select(n => n.Lines.Select(l => CompiledRule.CanApply(l.Rule) ? CompiledRule.Of(l.Rule, modlist) : new CompiledRule(l.Rule, Never)).ToArray())];
        Keys = [.. nodes.Select(n => Key(n.Keyword))];
        Texts = [.. nodes.Select(n => (n.Keyword.EditorId ?? modlist.KeywordEditorId(n.Keyword.Form!.Value)) is { } id ? AsciiText.Lower(id) : null)];
        // a keyword is indexed only when every one of its lines that can match requires one of a known set of keys or texts; one with none is never tried
        var live = nodes.Select((n, i) => (Node: n, Position: i, Lines: n.Lines.Where(l => CompiledRule.CanApply(l.Rule)).ToList())).Where(n => n.Lines.Count > 0).ToList();
        var indexed = live.Where(n => n.Lines.All(l => l.Required is { Count: > 0 } || l.Needles is { Count: > 0 })).ToList();
        _scanned = [.. live.Select(n => n.Position).Except(indexed.Select(n => n.Position))];
        _byKey = indexed.SelectMany(n => n.Lines.SelectMany(l => l.Required ?? []).Distinct().Select(k => (Key: k, n.Position)))
            .GroupBy(e => e.Key)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Position).ToArray());
        _byText = new SubstringIndex<int>(indexed.SelectMany(n => n.Lines.Where(l => l.Required is null).SelectMany(l => l.Needles!).Distinct().Select(t => (t, n.Position))));
    }

    public IReadOnlyList<KidNode> Nodes { get; }

    /// <summary>Whether some keyword is tried on every record, its lines requiring nothing the index knows.</summary>
    public bool Scans => _scanned.Length > 0;

    private static RecordMatch Never { get; } = static _ => false;

    /// <summary>Each node's lines, compiled, in order.</summary>
    public CompiledRule[][] Rules { get; }

    /// <summary>Each node's keyword as an index key.</summary>
    public KidKey[] Keys { get; }

    /// <summary>Each node's keyword's lowercase editor ID; null when it has none.</summary>
    public string?[] Texts { get; }

    /// <summary>The positions to try for a record, in order: those its form, keywords, effect's keywords, plugin, texts and keyword editor IDs make worth trying, or may.</summary>
    /// <param name="record">The record.</param>
    /// <param name="editorIds">Whether its editor ID exists in game.</param>
    public KidCandidates For(EffectiveContext record, bool editorIds)
    {
        var candidates = new KidCandidates(_scanned);
        var positions = candidates.Added;
        Add(positions, KidKey.Of(record.FormKey));
        foreach (var keyword in record.Keywords)
        {
            Add(positions, KidKey.Of(keyword));
        }
        if (record.EffectKeywords is { } effects)
        {
            foreach (var keyword in effects)
            {
                Add(positions, KidKey.Of(keyword));
            }
        }
        foreach (var keyword in record.Effect?.KeywordRefs.OfType<RuntimeKeyword>() ?? [])
        {
            Add(positions, KidKey.Of(KidKeyKind.Runtime, AsciiText.Lower(keyword.EditorId)));
        }
        Add(positions, _plugins.GetOrAdd(record.FormKey.ModKey, static m => KidKey.Of(KidKeyKind.Plugin, AsciiText.Lower(m.FileName.String))));
        if (editorIds && record.LoweredEditorId is { } editorId)
        {
            Add(positions, KidKey.Of(KidKeyKind.Text, editorId));
            _byText.Find(editorId, positions);
        }
        if (record.LoweredName is { } name)
        {
            Add(positions, KidKey.Of(KidKeyKind.Text, name));
            _byText.Find(name, positions);
        }
        foreach (var keywordEditorId in record.LoweredKeywordEditorIds)
        {
            _byText.Find(keywordEditorId, positions);
        }
        if (record.Possible is { } possible)
        {
            positions.UnionWith(For(possible, editorIds).Added);
        }
        return candidates;
    }

    private void Add(SortedSet<int> positions, KidKey key)
    {
        if (_byKey.TryGetValue(key, out var found))
        {
            positions.UnionWith(found);
        }
    }

    /// <summary>The positions a lowercase text newly makes worth trying.</summary>
    public IEnumerable<int> HoldingText(string text)
    {
        var found = new List<int>();
        _byText.Find(text, found);
        return found;
    }

    /// <summary>The positions a key newly makes worth trying.</summary>
    public IEnumerable<int> Holding(KidKey key) => _byKey.GetValueOrDefault(key) ?? [];

    /// <summary>The index key of a keyword a record holds.</summary>
    public static KidKey Key(KidKeyword keyword) => keyword.Form is { } form ? KidKey.Of(form) : KidKey.Of(KidKeyKind.Runtime, AsciiText.Lower(keyword.EditorId!));
}
