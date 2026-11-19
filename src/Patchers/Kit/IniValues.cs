// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>An INI file's values by section and key, both case-insensitive, as Windows' profile functions read them.</summary>
public sealed class IniValues
{
    private readonly Dictionary<(string Section, string Key), string> _values = [];

    public static IniValues Read(TextReader reader)
    {
        var ini = new IniValues();
        var section = "";
        while (reader.ReadLine() is { } raw)
        {
            var line = raw.Trim();
            if (line is ['[', .., ']'])
            {
                section = line[1..^1].Trim().ToUpperInvariant();
            }
            else if (line is not [';', ..] && line.IndexOf('=', StringComparison.Ordinal) is > 0 and var equals)
            {
                ini._values.TryAdd((section, line[..equals].Trim().ToUpperInvariant()), line[(equals + 1)..].Trim());
            }
        }
        return ini;
    }

    /// <summary>An INI in the data folder; null when there is none.</summary>
    public static IniValues? Open(Contract.IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
        if (stream is null)
        {
            return null;
        }
        using var reader = new StreamReader(stream);
        return Read(reader);
    }

    public string? Get(string section, string key) => _values.GetValueOrDefault((section.ToUpperInvariant(), key.ToUpperInvariant()));

    /// <summary>A value as Wine's <c>GetPrivateProfileIntW</c> reads it (profile.c:1529-1550): the leading integer of its first 29
    /// characters, quotes around it dropped (<c>PROFILE_CopyEntry</c>), read by <c>RtlUnicodeStringToInteger</c> in base 0 (rtlstr.c:1437-1512).</summary>
    /// <param name="section">The section.</param>
    /// <param name="key">The key.</param>
    /// <param name="fallback">What a missing or empty value reads as.</param>
    public int GetInt(string section, string key, int fallback)
    {
        if (Get(section, key) is not { } value)
        {
            return fallback;
        }
        var quoted = value.Length > 1 && value[0] is '\'' or '"' && value[^1] == value[0];
        if (quoted)
        {
            value = value[1..];
        }
        var buffer = value[..Math.Min(value.Length, 29)];
        if (quoted && value.Length <= 30)
        {
            buffer = buffer[..^1];
        }
        return buffer.Length == 0 ? fallback : RtlInteger(buffer);
    }

    // whitespace and control characters skipped, a sign, a 0b, 0o or 0x prefix, then digits until one outside the base, wrapping at 32 bits
    private static int RtlInteger(string text)
    {
        var i = 0;
        while (i < text.Length && text[i] <= ' ')
        {
            i++;
        }
        var minus = i < text.Length && text[i] == '-';
        if (i < text.Length && text[i] is '+' or '-')
        {
            i++;
        }
        var radix = 10u;
        if (i + 1 < text.Length && text[i] == '0' && text[i + 1] is 'b' or 'o' or 'x')
        {
            radix = text[i + 1] switch { 'b' => 2u, 'o' => 8u, _ => 16u };
            i += 2;
        }
        var total = 0u;
        for (; i < text.Length; i++)
        {
            var digit = text[i] switch
            {
                >= '0' and <= '9' => text[i] - '0',
                >= 'A' and <= 'Z' => text[i] - 'A' + 10,
                >= 'a' and <= 'z' => text[i] - 'a' + 10,
                _ => -1,
            };
            if (digit < 0 || digit >= radix)
            {
                break;
            }
            total = unchecked((total * radix) + (uint)digit);
        }
        return unchecked((int)(minus ? 0u - total : total));
    }
}
