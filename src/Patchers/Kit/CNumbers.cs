// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Kit;

/// <summary>How a C++ <c>std::sto*</c> call ends.</summary>
public enum CNumberError
{
    /// <summary>It returned a value.</summary>
    None,

    /// <summary>It threw <c>std::invalid_argument</c>: no number at the start.</summary>
    InvalidArgument,

    /// <summary>It threw <c>std::out_of_range</c>.</summary>
    OutOfRange,
}

/// <summary>A number as <c>std::stof</c>, <c>std::stod</c> or <c>std::stoi</c> reads it.</summary>
/// <param name="Value">The value; null when it threw.</param>
/// <param name="Error">Whether and how it threw.</param>
/// <param name="Whole">Whether the number took the whole text, as strict parsers require.</param>
public sealed record CNumber(double? Value, CNumberError Error, bool Whole);

/// <summary>Reads numbers as the C++ standard library's <c>std::sto*</c> functions do: leading whitespace skipped, a numeric prefix taken, the rest ignored.</summary>
public static class CNumbers
{
    /// <summary>As <c>std::stof</c>: float range.</summary>
    public static CNumber Stof(string text) => Real(text, float.MaxValue);

    /// <summary>As <c>std::stod</c>: double range.</summary>
    public static CNumber Stod(string text) => Real(text, double.MaxValue);

    /// <summary>As <c>std::stoi</c>: a base-10 integer in 32-bit range.</summary>
    public static CNumber Stoi(string text) => Integer(text, int.MinValue, int.MaxValue);

    /// <summary>As <c>std::stoul</c> in base 10 on a 32-bit <c>unsigned long</c>; a minus sign wraps.</summary>
    public static CNumber Stoul(string text)
    {
        var number = Integer(text, -(double)uint.MaxValue, uint.MaxValue);
        return number.Value is < 0 ? number with { Value = uint.MaxValue + 1.0 + number.Value } : number;
    }

    private static CNumber Integer(string text, double min, double max)
    {
        var i = SkipSpace(text);
        var start = i;
        if (i < text.Length && text[i] is '+' or '-')
        {
            i++;
        }
        var digits = i;
        while (i < text.Length && char.IsAsciiDigit(text[i]))
        {
            i++;
        }
        if (i == digits)
        {
            return new CNumber(null, CNumberError.InvalidArgument, false);
        }
        var value = double.Parse(text[start..i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return value < min || value > max
            ? new CNumber(null, CNumberError.OutOfRange, false)
            : new CNumber(value, CNumberError.None, i == text.Length);
    }

    private static CNumber Real(string text, double max)
    {
        var i = SkipSpace(text);
        var start = i;
        if (i < text.Length && text[i] is '+' or '-')
        {
            i++;
        }
        var negative = start < text.Length && text[start] == '-';
        if (Word(text, i, "infinity") || Word(text, i, "inf"))
        {
            var end = i + (Word(text, i, "infinity") ? 8 : 3);
            return new CNumber(negative ? double.NegativeInfinity : double.PositiveInfinity, CNumberError.None, end == text.Length);
        }
        if (Word(text, i, "nan"))
        {
            return new CNumber(double.NaN, CNumberError.None, i + 3 == text.Length);
        }
        var mantissa = i;
        while (i < text.Length && char.IsAsciiDigit(text[i]))
        {
            i++;
        }
        if (i < text.Length && text[i] == '.')
        {
            i++;
            while (i < text.Length && char.IsAsciiDigit(text[i]))
            {
                i++;
            }
        }
        if (i == mantissa || (i == mantissa + 1 && text[mantissa] == '.'))
        {
            return new CNumber(null, CNumberError.InvalidArgument, false);
        }
        if (i < text.Length && text[i] is 'e' or 'E')
        {
            var exponent = i + 1;
            if (exponent < text.Length && text[exponent] is '+' or '-')
            {
                exponent++;
            }
            var digits = exponent;
            while (exponent < text.Length && char.IsAsciiDigit(text[exponent]))
            {
                exponent++;
            }
            if (exponent > digits)
            {
                i = exponent;
            }
        }
        var value = double.Parse(text[start..i], NumberStyles.Float, CultureInfo.InvariantCulture);
        return double.IsInfinity(value) || Math.Abs(value) > max
            ? new CNumber(null, CNumberError.OutOfRange, false)
            : new CNumber(value, CNumberError.None, i == text.Length);
    }

    private static int SkipSpace(string text)
    {
        var i = 0;
        while (i < text.Length && CText.IsSpace(text[i]))
        {
            i++;
        }
        return i;
    }

    private static bool Word(string text, int at, string word) =>
        at + word.Length <= text.Length && string.Compare(text, at, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) == 0;
}
