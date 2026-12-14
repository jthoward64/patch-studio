// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An element holding a list of like items, such as a record's keywords.</summary>
/// <param name="name">Its name as xEdit gives it.</param>
/// <param name="signature">The signature a path may name it by; null for one without.</param>
/// <param name="read">The items under its container's value, each the value its item field reads; null when the record lacks it.</param>
/// <param name="item">What each item is; it reads its value as given.</param>
/// <param name="adds">What an Edit adding a keyword to it adds; null for a list no Edit adds to.</param>
internal sealed class CsListField(string name, string? signature, Func<object, IReadOnlyList<object>?> read, CsField item, CsEditKind? adds = null)
    : CsField(name, signature, read)
{
    public CsEditKind? Adds => adds;

    // [n] is the nth item and the item name the first, as xEdit's GetElementByName finds the first child of that name
    public override (CsField Member, int Position)? Member(string segment) =>
        Index(segment) is { } index ? (item, index)
        : item.Name.Equals(segment, StringComparison.OrdinalIgnoreCase) ? (item, 0)
        : null;

    public override object? Value(object value, CsField member, int position) => Of(value) is var items && position >= 0 && position < items.Count ? items[position] : null;

    public override int Count(object value) => Of(value).Count;

    public override IEnumerable<CsElement> Items(object value, CsRecord record) => Of(value).Select(v => new CsElement(item, v, record));

    private static IReadOnlyList<object> Of(object value) => (IReadOnlyList<object>)value;
}
