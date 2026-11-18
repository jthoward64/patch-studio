// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>Biped slots as SkyPatcher and RobCo Patcher number them in rule lines: the flag's bit, so slot 30 is 0.</summary>
public static partial class RuleSlots
{
    public static string Write(int slot) => (slot - BipedSlotFlags.First).ToString(CultureInfo.InvariantCulture);

    /// <summary>A list entry read as <c>std::stoi</c> reads it: leading digits, the rest ignored.</summary>
    /// <returns>Null for an entry that changes no slot.</returns>
    public static int? Read(string text) =>
        Leading().Match(text) is { Success: true } match
        && int.TryParse(match.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var bit)
        && bit is >= 0 and <= BipedSlotFlags.Last - BipedSlotFlags.First
            ? bit + BipedSlotFlags.First
            : null;

    [GeneratedRegex(@"^\s*[+-]?\d+")]
    private static partial Regex Leading();
}
