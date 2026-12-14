// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An element of a record as xEdit names it, read from the record's Mutagen getter.</summary>
/// <param name="name">Its name as xEdit gives it, such as <c>DNAM - Data</c>.</param>
/// <param name="signature">The signature a path may name it by; null for one without.</param>
/// <param name="read">Its value under its container's value; null when the record lacks it.</param>
internal abstract class CsField(string name, string? signature, Func<object, object?> read)
{
    public string Name => name;

    public string? Signature => signature;

    public object? Read(object container) => read(container);

    /// <summary>The member a path segment names, and its position for a list's items; null when it names none.</summary>
    public virtual (CsField Member, int Position)? Member(string segment) => null;

    /// <summary>A member's value in this element's value; null when the record lacks it.</summary>
    public virtual object? Value(object value, CsField member, int position) => member.Read(value);

    /// <summary>The element's value as xEdit's <c>GetEditValue</c> gives it.</summary>
    public virtual string Text(object value, CsRecord record) => "";

    /// <summary>How many elements it holds, as xEdit's <c>ElementCount</c> gives it.</summary>
    public virtual int Count(object value) => 0;

    /// <summary>The elements it holds, in order.</summary>
    public virtual IEnumerable<CsElement> Items(object value, CsRecord record) => [];

    // [2] is the third element, and xEdit's StrToIntDef reads anything else in brackets as 0
    protected static int? Index(string segment) =>
        segment is ['[', .., ']'] ? int.TryParse(segment[1..^1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) ? index : 0 : null;
}
