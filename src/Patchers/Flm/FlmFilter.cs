// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Flm;

/// <summary>What a filter decides for the entry it guards.</summary>
internal enum FlmFilterResult
{
    /// <summary>The entry is invalid.</summary>
    Invalid,

    /// <summary>The entry applies.</summary>
    Met,

    /// <summary>The entry is skipped.</summary>
    Unmet,
}

/// <summary>Plugin conditions as <c>EvaluateFilter</c> decides them at data load (Utility.hpp:231-303).</summary>
internal static class FlmFilter
{
    private static readonly string[] Extensions = [".esp", ".esl", ".esm"];

    /// <param name="filter">The filter as <see cref="FlmText.SanitizeFilter"/> leaves it.</param>
    /// <param name="modlist">Which plugins are loaded.</param>
    public static FlmFilterResult Evaluate(string filter, IModlistContext modlist)
    {
        // comma sections are OR'd, the conditions in each AND'd
        foreach (var section in FlmText.Split(filter, ','))
        {
            var met = true;
            foreach (var condition in Conditions(section))
            {
                if (condition[0] is not ('+' or '-'))
                {
                    return FlmFilterResult.Invalid;
                }
                if (Loaded(condition[1..], modlist) != (condition[0] == '+'))
                {
                    met = false;
                    break;
                }
            }
            if (met)
            {
                return FlmFilterResult.Met;
            }
        }
        return FlmFilterResult.Unmet;
    }

    // each condition ends at the first extension after the last; the separator after it is skipped unread, and the loop stops
    // once fewer than two extensions remain, so a later condition with the same extension as an earlier one is never read
    private static List<string> Conditions(string section)
    {
        List<string> conditions = [];
        var next = -1;
        while (true)
        {
            var previous = next + 1;
            var positions = previous > section.Length
                ? []
                : Extensions.Select(e => section.IndexOf(e, previous, StringComparison.Ordinal)).Where(p => p > 0).ToList();
            if (positions.Count == 0)
            {
                break;
            }
            next = positions.Min() + 4;
            conditions.Add(section[previous..next]);
            if (positions.Count <= 1)
            {
                break;
            }
        }
        return conditions;
    }

    private static bool Loaded(string plugin, IModlistContext modlist) =>
        modlist.LoadOrder.Any(p => p.FileName.String.Equals(plugin, StringComparison.OrdinalIgnoreCase));
}
