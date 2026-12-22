// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>What a chance roll is seeded from.</summary>
internal enum BosSeeding
{
    /// <summary>The reference: <c>chance</c>, or no chance field.</summary>
    Reference,

    /// <summary>Its location and base: <c>chanceL</c>.</summary>
    Location,

    /// <summary>The clock, or the seed the line gives: <c>chanceR</c>.</summary>
    Anew,
}

/// <summary>A chance field as BOS reads it (RNG.cpp).</summary>
/// <param name="Percent">The chance in percent.</param>
/// <param name="Seeding">What its rolls are seeded from.</param>
/// <param name="Seed">The seed it gives after the chance; 0 without one.</param>
internal sealed partial record BosChance(double Percent, BosSeeding Seeding, ulong Seed)
{
    public static BosChance Always { get; } = new(100, BosSeeding.Reference, 0);

    /// <summary>Whether it is always passed, without a roll.</summary>
    public bool Certain => Percent >= 100;

    /// <summary>The numbers in a chance field's brackets; none without brackets.</summary>
    public static string[] Arguments(string field) => InBrackets().Match(field) is { Success: true } match ? match.Groups[1].Value.Split(',') : [];

    /// <summary>A chance of floats with a seed after it, as 2.x on reads it, 2.x without the seed.</summary>
    /// <returns>Null for a number BOS cannot read, which throws.</returns>
    public static BosChance? Of(string field, BosSeeding seeding, bool seeded)
    {
        var arguments = Arguments(field);
        if (arguments.Length == 0)
        {
            return Always with { Seeding = seeding };
        }
        if (CNumbers.Stof(arguments[0]).Value is not { } percent)
        {
            return null;
        }
        if (!seeded || arguments.Length < 2)
        {
            return new BosChance(percent, seeding, 0);
        }
        var text = arguments[1];
        return ulong.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var seed) ? new BosChance(percent, seeding, seed)
            : CNumbers.Stoul(text).Value is { } prefix ? new BosChance(percent, seeding, (ulong)prefix) : null;
    }

    [GeneratedRegex(@"\((.*?)\)")]
    private static partial Regex InBrackets();
}
