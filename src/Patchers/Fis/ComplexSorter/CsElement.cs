// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An element one record has, as xEdit's <c>ElementByPath</c> finds it.</summary>
/// <param name="Field">What it is.</param>
/// <param name="Value">Its value, read from the record's getter.</param>
/// <param name="Record">The record.</param>
internal readonly record struct CsElement(CsField Field, object Value, CsRecord Record)
{
    public string Text => Field.Text(Value, Record);

    public int Count => Field.Count(Value);

    public IEnumerable<CsElement> Items => Field.Items(Value, Record);

    /// <summary>The element a path segment names in it; null when it has none.</summary>
    public CsElement? Child(string segment) =>
        Field.Member(segment) is var (member, position) && Field.Value(Value, member, position) is { } value ? new CsElement(member, value, Record) : null;

    /// <summary>The record a link names, as the load order leaves it; null for another element, a null link and a record the load order lacks.</summary>
    public CsRecord? Target => Field is CsLinkField link ? link.Target(Value, Record) : null;

    /// <summary>The editor ID of the record a link names; null for another element, a null link and a record the load order lacks.</summary>
    public string? EditorId => Field is CsLinkField link ? link.EditorId(Value, Record) : null;

    /// <summary>The editor IDs of the records the links it holds name, as Complex Sorter's <c>recordReadKeywords</c> reads them.</summary>
    public IEnumerable<string> EditorIds => Items.Select(i => i.EditorId).OfType<string>();
}
