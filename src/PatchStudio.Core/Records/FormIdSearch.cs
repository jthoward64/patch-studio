// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <summary>Whether a search names a record's form ID, as written in xEdit and the console or in part.</summary>
public static class FormIdSearch
{
    /// <param name="search">Hex digits, optionally after <c>0x</c>.</param>
    /// <param name="record">The record.</param>
    /// <remarks>
    /// Seven or eight digits are a full form ID whose load order prefix is ignored: the last six digits, or the last
    /// three after an <c>FE</c> light plugin prefix. Fewer digits match anywhere in the six-digit ID.
    /// </remarks>
    public static bool Matches(string search, FormKey record)
    {
        var digits = search.Trim();
        if (digits.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            digits = digits[2..];
        }
        if (digits.Length == 0 || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _))
        {
            return false;
        }
        var id = record.ID.ToString("X6", CultureInfo.InvariantCulture);
        return digits.Length switch
        {
            <= 6 => id.Contains(digits, StringComparison.OrdinalIgnoreCase),
            8 when digits.StartsWith("FE", StringComparison.OrdinalIgnoreCase) => record.ID < 0x1000 && id[3..].Equals(digits[5..], StringComparison.OrdinalIgnoreCase),
            7 or 8 => id.Equals(digits[^6..], StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }
}
