// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Ier;

/// <summary>An Item Equip Restrictor keyword's parameters: <c>Kind:filters[:debuff]</c>, the filters split by <c>,</c> into any of, each by <c>+</c> into all of (RestrictData.cpp:258-279).</summary>
/// <param name="Kind">What it restricts.</param>
/// <param name="Any">The actors it allows: any of these groups, each matched when all its filters are.</param>
/// <param name="Debuff">The perk or spell by editor ID the player gets in place of the restriction; null for none.</param>
internal sealed record IerKeyword(IerKind Kind, IReadOnlyList<IReadOnlyList<string>> Any, string? Debuff)
{
    /// <summary>The flags a filter can name (RestrictData.cpp:13-29).</summary>
    public static IReadOnlyList<string> Flags { get; } = ["Female", "Male", "Player", "NPC", "Combat"];

    public static IerKeyword? Parse(string editorId)
    {
        if (IerKind.Of(editorId) is not { } kind)
        {
            return null;
        }
        var parts = editorId.Split(':');
        return new IerKeyword(
            kind,
            [.. parts[1].Split(',').Where(f => f.Length > 0).Select(f => (IReadOnlyList<string>)[.. f.Split('+').Where(p => p.Length > 0)])],
            parts.Length > 2 && parts[2].Length > 0 ? parts[2] : null);
    }

    /// <summary>A flag's own name, heading the choice of allowing or refusing it.</summary>
    public static string SectionOf(string flag) => flag switch
    {
        "Female" => Strings.SectionFemale,
        "Male" => Strings.SectionMale,
        "Player" => Strings.SectionPlayer,
        "NPC" => Strings.SectionNpc,
        _ => Strings.SectionCombat,
    };

    /// <summary>The one flag it allows or refuses, and no debuff; null for another.</summary>
    public string? OnlyFlag => Any is [[var only]] && Debuff is null && Flags.Contains(only.TrimStart('!')) ? only.TrimStart('!') : null;

    /// <summary>The actors it allows, in words.</summary>
    public string Who => string.Join(Strings.Or, Any.Select(g => string.Join(Strings.And, g.Select(Filter))));

    /// <summary>What it does, in words.</summary>
    public string Describe() => Debuff is null ? Kind.Describe(Who) : Strings.FormatDebuff(Kind.Describe(Who), Debuff);

    // as RestrictFilter::Filter reads it (RestrictData.cpp:3-73)
    private static string Filter(string filter)
    {
        if (filter is ['!', ..])
        {
            return Strings.FormatNot(Filter(filter[1..]));
        }
        var open = filter.IndexOf('(', StringComparison.Ordinal);
        var close = open < 0 ? -1 : open + filter.AsSpan(open).IndexOf(')');
        return filter switch
        {
            "Male" => Strings.FilterMale,
            "Female" => Strings.FilterFemale,
            "Player" => Strings.FilterPlayer,
            "NPC" => Strings.FilterNpc,
            "Combat" => Strings.FilterCombat,
            _ when close > open + 1 && filter.StartsWith("Level(", StringComparison.Ordinal) => Strings.FormatFilterLevel(filter[(open + 1)..close]),
            _ when close > open + 1 => Strings.FormatFilterAtLeast(filter[..open], filter[(open + 1)..close]),
            _ => Strings.FormatFilterHas(filter),
        };
    }
}
