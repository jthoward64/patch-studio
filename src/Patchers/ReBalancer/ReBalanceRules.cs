// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Balancer v1.0.pas

using System.Globalization;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.ReBalancer;

/// <summary>A record's new damage or armor rating from the rules, read in order.</summary>
internal static class ReBalanceRules
{
    public const string HasKeyword = "keyword";
    public const string NameContains = "name";
    public const string EditorIdContains = "editor-id";

    /// <returns>Null unless at least two rules match, as one gives the range and another places the item in it.</returns>
    /// <remarks>
    /// A rule's value "a-b" sets the range, any other number scales its span. A match on a rule with else on skips the rules after it up to and
    /// including the first with else off.
    /// </remarks>
    public static int? Value(IRecordContext record, IReadOnlyList<TableRow> rules)
    {
        double low = 0, span = 0;
        var (matched, skipping) = (0, false);
        foreach (var rule in rules)
        {
            if (rule.Cells is not [var condition, var text, var value, var otherwise])
            {
                continue;
            }
            var orElse = otherwise == "true";
            if (skipping)
            {
                skipping = orElse;
                continue;
            }
            if (!Matches(record, condition, text) || !Apply(value, ref low, ref span))
            {
                continue;
            }
            matched++;
            skipping = orElse;
        }
        // Delphi turns a float into an integer with banker's rounding
        return matched < 2 ? null : (int)Math.Round(low + span, MidpointRounding.ToEven);
    }

    private static bool Matches(IRecordContext record, string condition, string text) => text.Length > 0 && condition switch
    {
        HasKeyword => record.HasKeyword(text),
        NameContains => record.Name?.Contains(text, StringComparison.Ordinal) == true,
        EditorIdContains => record.EditorId?.Contains(text, StringComparison.Ordinal) == true,
        _ => false,
    };

    // a dash after the first character makes a range, as the script's Pos('-', value) > 1
    private static bool Apply(string value, ref double low, ref double span)
    {
        var dash = value.IndexOf('-', StringComparison.Ordinal);
        if (dash > 0)
        {
            if (!Number(value[..dash], out var from) || !Number(value[(dash + 1)..], out var to))
            {
                return false;
            }
            (low, span) = (from, to - from);
            return true;
        }
        if (!Number(value, out var scale))
        {
            return false;
        }
        span *= scale;
        return true;
    }

    private static bool Number(string text, out double number) => double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out number);
}
