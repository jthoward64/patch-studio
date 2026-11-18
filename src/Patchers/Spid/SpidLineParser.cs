// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>A regular distribution line's sections as SPID's component parsers read them (LookupConfigs.h:338-591); null for a line SPID skips.</summary>
internal static class SpidLineParser
{
    private static readonly string[] Types = ["Form", "Spell", "Perk", "Item", "Shout", "LevSpell", "Package", "Outfit", "Keyword", "Faction", "SleepOutfit", "Skin"];

    /// <param name="key">The key as written.</param>
    /// <param name="value">The value as <see cref="SpidText.Sanitize"/> leaves it.</param>
    /// <param name="source">The line.</param>
    public static SpidEntry? Parse(string key, string value, RuleSource source)
    {
        var name = key.StartsWith("Final", StringComparison.Ordinal) ? key[5..] : key;
        if (!Types.Contains(name, StringComparer.Ordinal) || SpidText.Split(value) is not { } sections || sections[0].Length == 0
            || SpidReference.Parse(sections[0]) is not { } form)
        {
            return null;
        }
        var type = Enum.Parse<SpidType>(name);
        if (Strings(sections[1]) is not { } strings || Forms(sections[2]) is not { } forms || Levels(sections[3]) is not { } levels
            || Count(sections[5], type) is not { } count || Chance(sections[6]) is not { } chance)
        {
            return null;
        }
        return new SpidEntry(source, key, type, form, value, strings, forms, levels, Traits(sections[4]), count, chance);
    }

    // an empty piece outside a + group throws
    private static SpidStrings? Strings(string section)
    {
        if (SpidText.IsNone(section))
        {
            return SpidStrings.None;
        }
        List<string> all = [], not = [], match = [], any = [];
        foreach (var piece in SpidText.List(section, ','))
        {
            switch (piece)
            {
                case var _ when piece.Contains('+', StringComparison.Ordinal):
                    all.AddRange(SpidText.List(piece, '+'));
                    break;
                case "":
                    return null;
                case ['-', .. var rest]:
                    not.Add(rest);
                    break;
                case ['*', .. var rest]:
                    any.Add(rest);
                    break;
                default:
                    match.Add(piece);
                    break;
            }
        }
        return new SpidStrings(all, not, match, any);
    }

    private static SpidForms? Forms(string section)
    {
        if (SpidText.IsNone(section))
        {
            return SpidForms.None;
        }
        List<SpidReference> all = [], not = [], match = [];
        foreach (var piece in SpidText.List(section, ','))
        {
            if (piece.Contains('+', StringComparison.Ordinal))
            {
                foreach (var part in SpidText.List(piece, '+'))
                {
                    if (SpidReference.Parse(part) is not { } reference)
                    {
                        return null;
                    }
                    all.Add(reference);
                }
                continue;
            }
            if (piece.Length == 0 || SpidReference.Parse(piece is ['-', .. var rest] ? rest : piece) is not { } parsed)
            {
                return null;
            }
            (piece[0] == '-' ? not : match).Add(parsed);
        }
        return new SpidForms(all, not, match);
    }

    // the last actor level piece wins; a skill piece is marked, its numbers checked as SPID reads them
    private static SpidLevels? Levels(string section)
    {
        if (SpidText.IsNone(section))
        {
            return SpidLevels.None;
        }
        var levels = SpidLevels.None;
        foreach (var piece in SpidText.List(section, ','))
        {
            if (piece.Contains('(', StringComparison.Ordinal))
            {
                var cleaned = CText.Trim(new string([.. piece.Select(c => char.IsAsciiLetterOrDigit(c) ? c : ' ')]));
                var tokens = (piece[0] == 'w' ? cleaned[1..] : cleaned).Split(' ');
                if (Number(tokens[0]) is not { } skill)
                {
                    return null;
                }
                if (skill < 18)
                {
                    if (tokens.Length < 2 || tokens.Skip(1).Take(2).Any(t => Number(t) is null))
                    {
                        return null;
                    }
                    levels = levels with { Skills = true };
                }
                continue;
            }
            var bounds = piece.Split('/');
            if (bounds.Take(2).Select(Number).ToList() is not { } parsed || parsed.Any(n => n is null))
            {
                return null;
            }
            levels = levels with { Min = (ushort)parsed[0]!.Value, Max = bounds.Length > 1 ? (ushort)parsed[1]!.Value : ushort.MaxValue };
        }
        return levels;
    }

    // unknown tokens are ignored; a later token for a trait overrides
    private static SpidTraits Traits(string section)
    {
        var traits = SpidTraits.None;
        if (SpidText.IsNone(section))
        {
            return traits;
        }
        foreach (var token in SpidText.List(section, '/'))
        {
            traits = token switch
            {
                "M" or "-F" => traits with { Female = false },
                "F" or "-M" => traits with { Female = true },
                "U" or "-U" => traits with { Unique = token == "U" },
                "S" or "-S" => traits with { Summonable = token == "S" },
                "C" or "-C" => traits with { Child = token == "C" },
                "L" or "-L" => traits with { Leveled = token == "L" },
                "T" or "-T" => traits with { Teammate = token == "T" },
                "D" or "-D" => traits with { Dead = token == "D" },
                _ => traits,
            };
        }
        return traits;
    }

    // a package's index, else a count or count range
    private static (int Min, int Max)? Count(string section, SpidType type)
    {
        if (SpidText.IsNone(section))
        {
            return type == SpidType.Package ? (0, 0) : (1, 1);
        }
        if (type == SpidType.Package)
        {
            return CNumbers.Stoi(section).Value is { } index ? ((int)index, (int)index) : null;
        }
        var pair = section.Split('-');
        if (CNumbers.Stoi(pair[0]).Value is not { } min)
        {
            return null;
        }
        if (pair.Length == 1)
        {
            return ((int)min, (int)min);
        }
        return CNumbers.Stoi(pair[1]).Value is { } max ? ((int)min, (int)max) : null;
    }

    // a trailing ! makes the roll the same for an actor each time, which is still decided per actor
    private static double? Chance(string section)
    {
        if (SpidText.IsNone(section))
        {
            return 1;
        }
        var numeric = section.EndsWith('!', StringComparison.Ordinal) ? section[..^1] : section;
        if (SpidText.IsNone(numeric))
        {
            return 1;
        }
        return CNumbers.Stod(numeric).Value is { } percent ? percent / 100 : null;
    }

    private static uint? Number(string text) => CNumbers.Stoul(text).Value is { } value ? (uint)value : null;
}
