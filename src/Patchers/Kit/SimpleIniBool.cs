// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>A value as SimpleIni 4.26's <c>GetBoolValue</c> reads it (SimpleIni.h:2308-2343): only its first characters count.</summary>
public static class SimpleIniBool
{
    /// <param name="value">The raw value; null when the key is missing.</param>
    /// <param name="fallback">What a missing, empty or unrecognised value reads as.</param>
    public static bool Read(string? value, bool fallback) => value switch
    {
        null or "" => fallback,
        [('t' or 'T' or 'y' or 'Y' or '1'), ..] => true,
        [('f' or 'F' or 'n' or 'N' or '0'), ..] => false,
        [('o' or 'O'), ('n' or 'N'), ..] => true,
        [('o' or 'O'), ('f' or 'F'), ..] => false,
        _ => fallback,
    };
}
