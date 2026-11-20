// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Collections.Immutable;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>A project's Edits by the record they target; a record with none gives an empty sequence.</summary>
internal sealed class EditsByRecord(ImmutableDictionary<FormKey, IReadOnlyList<AppliedEdit>> edits) : ILookup<FormKey, AppliedEdit>
{
    public static readonly EditsByRecord None = new([]);

    public ImmutableDictionary<FormKey, IReadOnlyList<AppliedEdit>> Lists => edits;

    public IEnumerable<AppliedEdit> this[FormKey key] => edits.GetValueOrDefault(key) ?? [];

    public int Count => edits.Count;

    public bool Contains(FormKey key) => edits.ContainsKey(key);

    public IEnumerator<IGrouping<FormKey, AppliedEdit>> GetEnumerator() => edits.Select(e => (IGrouping<FormKey, AppliedEdit>)new Group(e.Key, e.Value)).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class Group(FormKey key, IReadOnlyList<AppliedEdit> edits) : IGrouping<FormKey, AppliedEdit>
    {
        public FormKey Key => key;

        public IEnumerator<AppliedEdit> GetEnumerator() => edits.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
