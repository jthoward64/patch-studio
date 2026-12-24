// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Core.Modlists.ModManagers;

/// <summary>Decodes QSettings INI values (<c>qsettings.cpp</c> <c>iniUnescapedStringList</c>, <c>stringToVariant</c>).</summary>
internal static class QtIniValue
{
    // unquoted commas make a QSettings string list
    public static string[] Unescape(string value)
    {
        var items = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        var currentQuoted = false;
        var chopLimit = 0;
        var i = 0;
        SkipSpaces();
        while (i < value.Length)
        {
            var ch = value[i];
            if (ch == '\\')
            {
                i++;
                if (i >= value.Length)
                {
                    break;
                }
                var code = value[i++];
                switch (code)
                {
                    case 'a': current.Append('\a'); break;
                    case 'b': current.Append('\b'); break;
                    case 'f': current.Append('\f'); break;
                    case 'n': current.Append('\n'); break;
                    case 'r': current.Append('\r'); break;
                    case 't': current.Append('\t'); break;
                    case 'v': current.Append('\v'); break;
                    case '"' or '?' or '\'' or '\\': current.Append(code); break;
                    case 'x': current.Append(ReadEscape(16)); break;
                    case >= '0' and <= '7': i--; current.Append(ReadEscape(8)); break;
                    default: break;
                }
                chopLimit = current.Length;
            }
            else if (ch == '"')
            {
                i++;
                currentQuoted = true;
                quoted = !quoted;
                if (!quoted)
                {
                    SkipSpaces();
                }
            }
            else if (ch == ',' && !quoted)
            {
                items.Add(Finish());
                i++;
                SkipSpaces();
            }
            else
            {
                current.Append(ch);
                i++;
            }
        }
        items.Add(Finish());
        return [.. items];

        void SkipSpaces()
        {
            while (i < value.Length && value[i] is ' ' or '\t')
            {
                i++;
            }
        }

        string Finish()
        {
            if (!currentQuoted)
            {
                var end = current.Length;
                while (end > chopLimit && current[end - 1] is ' ' or '\t')
                {
                    end--;
                }
                current.Length = end;
            }
            var s = current.ToString();
            current.Clear();
            currentQuoted = false;
            chopLimit = 0;
            return s;
        }

        char ReadEscape(int radix)
        {
            var result = 0;
            while (i < value.Length && Uri.IsHexDigit(value[i]))
            {
                var digit = Convert.ToInt32(value[i].ToString(), 16);
                if (digit >= radix)
                {
                    break;
                }
                result = (result * radix) + digit;
                i++;
            }
            return (char)result;
        }
    }

    // each character stands for one byte of UTF-8 text
    public static string UnwrapByteArray(string value)
    {
        if (!value.StartsWith("@ByteArray(", StringComparison.Ordinal) || !value.EndsWith(')', StringComparison.Ordinal))
        {
            return value;
        }
        var bytes = value["@ByteArray(".Length..^1];
        return bytes.Any(c => c > 0xFF) ? bytes : Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(bytes));
    }
}
