// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Inclusive bounds on a leveled list entry's level or count, which the game holds unsigned in 16 bits.</summary>
/// <param name="Min">The lowest passing; null for none.</param>
/// <param name="Max">The highest passing; null for none.</param>
public readonly record struct EntryBound(int? Min, int? Max)
{
    /// <summary>The bounds of a relation to a number, such as <c>&lt;=</c> and 5; an empty relation is equality.</summary>
    /// <returns>Null when no value passes.</returns>
    public static EntryBound? Of(string relation, int number) => relation switch
    {
        "<" => number == 0 ? null : new EntryBound(null, number - 1),
        "<=" => new EntryBound(null, number),
        ">" => number == ushort.MaxValue ? null : new EntryBound(number + 1, null),
        ">=" => new EntryBound(number == 0 ? null : number, null),
        _ => new EntryBound(number, number),
    };
}
