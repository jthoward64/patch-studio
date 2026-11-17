// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;

namespace PatchStudio.Core.GameSetup.ModManagers;

/// <summary>Decodes QSettings INI keys: <c>\</c> as <c>/</c>, <c>%XX</c> and <c>%UXXXX</c> escapes (<c>qsettings.cpp</c> <c>iniUnescapedKey</c>).</summary>
internal static class QtIniKey
{
    public static string Unescape(string key)
    {
        var result = new StringBuilder(key.Length);
        for (var i = 0; i < key.Length; i++)
        {
            var ch = key[i];
            if (ch == '\\')
            {
                result.Append('/');
                continue;
            }
            if (ch != '%' || i == key.Length - 1)
            {
                result.Append(ch);
                continue;
            }
            var digits = key[i + 1] == 'U' ? 4 : 2;
            var first = digits == 4 ? i + 2 : i + 1;
            if (first + digits <= key.Length
                && ushort.TryParse(key.AsSpan(first, digits), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
            {
                result.Append((char)code);
                i = first + digits - 1;
            }
            else
            {
                result.Append('%');
            }
        }
        return result.ToString();
    }
}
