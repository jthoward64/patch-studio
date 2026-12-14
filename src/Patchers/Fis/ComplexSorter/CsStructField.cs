// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An element holding named members: a record, a subrecord struct or a struct in one.</summary>
/// <param name="name">Its name as xEdit gives it.</param>
/// <param name="signature">The signature a path may name it by; null for one without.</param>
/// <param name="read">Its value under its container's value; null when the record lacks it.</param>
/// <param name="members">Its members, in xEdit's order.</param>
internal sealed class CsStructField(string name, string? signature, Func<object, object?> read, IReadOnlyList<CsField> members) : CsField(name, signature, read)
{
    public IReadOnlyList<CsField> Members => members;

    // by name in any case first, then a four-letter segment by signature, as xEdit's ResolveElementName looks
    public override (CsField Member, int Position)? Member(string segment)
    {
        if (Index(segment) is { } index)
        {
            return index >= 0 && index < members.Count ? (members[index], 0) : null;
        }
        var named = members.FirstOrDefault(m => m.Name.Equals(segment, StringComparison.OrdinalIgnoreCase))
            ?? (segment.Length == 4 ? members.FirstOrDefault(m => m.Signature == segment) : null);
        return named is null ? null : (named, 0);
    }

    public override int Count(object value) => members.Count(m => m.Read(value) is not null);

    public override IEnumerable<CsElement> Items(object value, CsRecord record) =>
        members.Select(m => m.Read(value) is { } read ? new CsElement(m, read, record) : (CsElement?)null).OfType<CsElement>();
}
