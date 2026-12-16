// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>Some of a selection's records, in its order, read through the selection's own list.</summary>
/// <param name="selection">Every record selected; shared, never changed.</param>
/// <param name="at">The positions in it of the records in the subset, ascending.</param>
internal sealed class RecordSubset(FormKey[] selection, int[] at) : IReadOnlyList<FormKey>
{
    public FormKey this[int index] => selection[at[index]];

    public int Count => at.Length;

    public IEnumerator<FormKey> GetEnumerator() => at.Select(i => selection[i]).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
