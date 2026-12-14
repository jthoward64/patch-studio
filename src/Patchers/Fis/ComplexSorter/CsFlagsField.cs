// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An element holding flags, each a member named as xEdit names its bit.</summary>
/// <param name="name">Its name as xEdit gives it.</param>
/// <param name="signature">The signature a path may name it by; null for one without.</param>
/// <param name="read">The flags' bits under its container's value; null when the record lacks it.</param>
/// <param name="names">The flags' names by bit.</param>
internal sealed class CsFlagsField(string name, string? signature, Func<object, ulong?> read, IReadOnlyList<string> names) : CsField(name, signature, v => read(v))
{
    private const string Set = "1";

    private readonly IReadOnlyList<CsField> _flags = [.. names.Select((n, bit) => new CsTextField(n, null, v => (Bits(v) & (1UL << bit)) != 0 ? Set : null))];

    /// <summary>How many of the named flags are set.</summary>
    public int Matching(object value, IEnumerable<string> flags) =>
        flags.Count(f => _flags.FirstOrDefault(m => m.Name.Equals(f, StringComparison.OrdinalIgnoreCase)) is { } flag && flag.Read(value) is not null);

    /// <summary>How many flags are set, as Complex Sorter counts the ones in xEdit's edit value.</summary>
    public static int SetCount(object value) => BitOperations.PopCount(Bits(value));

    public override (CsField Member, int Position)? Member(string segment) =>
        _flags.FirstOrDefault(f => f.Name.Equals(segment, StringComparison.OrdinalIgnoreCase)) is { } flag ? (flag, 0) : null;

    // a digit for each bit up to the last set one
    public override string Text(object value, CsRecord record) =>
        string.Concat(Enumerable.Range(0, 64 - BitOperations.LeadingZeroCount(Bits(value))).Select(b => (Bits(value) & (1UL << b)) != 0 ? '1' : '0'));

    private static ulong Bits(object value) => (ulong)value;
}
