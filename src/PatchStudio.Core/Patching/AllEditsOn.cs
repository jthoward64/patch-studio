// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Collections.Immutable;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>Each record's Edits from plugins, then those frameworks apply; a record with none gives an empty sequence.</summary>
internal sealed class AllEditsOn(EditsByRecord edits, ImmutableDictionary<FormKey, IReadOnlyList<(Projects.RuleLayer Layer, AppliedEdit Edit)>> written)
    : ILookup<FormKey, AppliedEdit>
{
    public IEnumerable<AppliedEdit> this[FormKey key] =>
        written.TryGetValue(key, out var writes) ? edits[key].Concat(writes.Select(w => w.Edit)) : edits[key];

    public int Count => edits.Count + written.Keys.Count(k => !edits.Contains(k));

    public bool Contains(FormKey key) => edits.Contains(key) || written.ContainsKey(key);

    public IEnumerator<IGrouping<FormKey, AppliedEdit>> GetEnumerator() =>
        edits.Select(g => g.Key).Concat(written.Keys.Where(k => !edits.Contains(k))).Select(k => (IGrouping<FormKey, AppliedEdit>)new Group(k, this[k])).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class Group(FormKey key, IEnumerable<AppliedEdit> edits) : IGrouping<FormKey, AppliedEdit>
    {
        public FormKey Key => key;

        public IEnumerator<AppliedEdit> GetEnumerator() => edits.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
