// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Whether a rule applies, ordered so that all of several holding is the least of them and any of them the greatest.</summary>
public enum Verdict
{
    No,

    /// <summary>Only the running game can tell.</summary>
    Unknown,

    /// <summary>It does if rolls the game makes, its own or those of rules before it, come out right.</summary>
    Possible,

    Yes,
}

public static class Verdicts
{
    public static Verdict Of(bool? known) => known switch { true => Verdict.Yes, false => Verdict.No, null => Verdict.Unknown };

    /// <summary>Whether something holds of a record: only possible when it does or not by how the rolls before come out.</summary>
    /// <param name="holds">Whether it holds of a record as given; static, as filters ask it millions of times.</param>
    /// <param name="asked">What <paramref name="holds"/> is asked about.</param>
    /// <param name="record">The record.</param>
    /// <param name="possible">The record's <see cref="Contract.IRecordContext.Possible"/>.</param>
    public static Verdict Of<T, TAsked>(Func<T, TAsked, bool?> holds, TAsked asked, T record, T? possible)
        where T : class
    {
        var held = holds(record, asked);
        return held is null || possible is null ? Of(held) : holds(possible, asked) switch { null => Verdict.Unknown, var other => other == held ? Of(held) : Verdict.Possible };
    }

    /// <summary>Whether giving a record what it may hold already does anything: certainly while it lacks it, even when a roll may give it.</summary>
    public static Verdict Lacks<T, TAsked>(Func<T, TAsked, bool> holds, TAsked asked, T record, T? possible)
        where T : class =>
        !holds(record, asked) ? Verdict.Yes : possible is null || holds(possible, asked) ? Verdict.No : Verdict.Possible;

    public static Verdict Not(this Verdict verdict) => verdict switch { Verdict.Yes => Verdict.No, Verdict.No => Verdict.Yes, _ => verdict };

    public static Verdict And(this Verdict first, Verdict second) => first < second ? first : second;

    public static Verdict Or(this Verdict first, Verdict second) => first > second ? first : second;
}
