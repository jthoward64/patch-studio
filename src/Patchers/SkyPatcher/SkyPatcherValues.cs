// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>SkyPatcher's checks of a value's text and the whole numbers it computes (utility.cpp:250-335).</summary>
internal static class SkyPatcherValues
{
    /// <summary>A value multiplied: rounded up (<c>MultRoundUp</c>, <c>ClampToInt32</c>).</summary>
    public static readonly WholeResult Value = new(MidpointRounding.ToPositiveInfinity, int.MinValue, int.MaxValue, Snaps: true);

    /// <summary>A weapon's damage or critical damage added to: rounded down (weapon.cpp:336-346, 634, 658).</summary>
    public static readonly WholeResult DamageSum = new(MidpointRounding.ToNegativeInfinity, 0, ushort.MaxValue);

    /// <summary>A weapon's damage or critical damage multiplied: rounded down (<c>MultRoundDown</c>, weapon.cpp:667, 734).</summary>
    public static readonly WholeResult DamageProduct = DamageSum with { Snaps = true };

    /// <summary>An armor's rating multiplied: rounded down, in the hundredths the game holds it in (armor.cpp:477-486, 636).</summary>
    public static readonly WholeResult Rating = new(MidpointRounding.ToNegativeInfinity, 0, uint.MaxValue, Snaps: true, PerOne: 100);

    private static readonly string[] Off = ["none", "false", "no", "0", "off"];

    /// <summary>As <c>IsSwitchOn</c>: anything but empty, <c>none</c>, <c>false</c>, <c>no</c>, <c>0</c> or <c>off</c>, in any case; absent is off.</summary>
    public static bool IsSwitchOn(string? value) =>
        value is not null && TrimAllSpace(value) is { Length: > 0 } on && !Off.Any(off => on.Equals(off, StringComparison.OrdinalIgnoreCase));

    /// <summary>As <c>IsNullValue</c>: <c>null</c> in any case.</summary>
    public static bool IsNull(string value) => TrimAllSpace(value).Equals("null", StringComparison.OrdinalIgnoreCase);

    /// <summary>As <c>std::stof</c>, in the precision it returns.</summary>
    public static CNumber Stof(string text) => CNumbers.Stof(text) is var number && number.Value is { } value ? number with { Value = (float)value } : number;

    /// <summary>As <c>cleanFactor</c>: a factor that is exactly a float, to seven digits.</summary>
    public static double CleanFactor(double factor) =>
        double.IsFinite(factor) && (float)factor == factor
            ? double.Parse(((float)factor).ToString("G7", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture)
            : factor;

    private static string TrimAllSpace(string value) => value.Trim(' ', '\t', '\r', '\n');
}
