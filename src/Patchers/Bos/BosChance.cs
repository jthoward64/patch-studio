// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>A chance field as BOS reads it (RNG.cpp:64-94).</summary>
internal static partial class BosChance
{
    /// <summary>The chance in percent: 100 without one; null for a number BOS cannot read, which throws.</summary>
    /// <param name="field">The field; read only when it holds <c>chance</c>.</param>
    public static double? Of(string? field)
    {
        if (field is null || !field.Contains("chance", StringComparison.Ordinal))
        {
            return 100;
        }
        var arguments = Arguments().Match(field) is { Success: true } match ? match.Groups[1].Value.Split(',') : [];
        return arguments.Length == 0 ? 100 : CNumbers.Stof(arguments[0]).Value;
    }

    [GeneratedRegex(@"\((.*?)\)")]
    private static partial Regex Arguments();
}
