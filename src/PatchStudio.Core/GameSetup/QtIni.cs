// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;

namespace PatchStudio.Core.GameSetup;

/// <summary>Reads INI files written by QSettings (Mod Organizer 2's <c>ModOrganizer.ini</c> and <c>meta.ini</c>).</summary>
internal sealed class QtIni
{
    private readonly Dictionary<string, string[]> _values;

    private QtIni(Dictionary<string, string[]> values) => _values = values;

    public static QtIni Load(string path) => Parse(File.ReadAllLines(path, Encoding.UTF8));

    public static QtIni Parse(IEnumerable<string> lines)
    {
        var values = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var section = "General";
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] is ';' or '#')
            {
                continue;
            }
            if (line[0] == '[' && line[^1] == ']')
            {
                section = UnescapeKey(line[1..^1]);
                continue;
            }
            var eq = line.IndexOf('=', StringComparison.Ordinal);
            if (eq <= 0)
            {
                continue;
            }
            var key = section + "/" + UnescapeKey(line[..eq].Trim());
            values[key] = UnescapeValue(line[(eq + 1)..]);
        }
        return new QtIni(values);
    }

    /// <param name="key">Section and key joined by <c>/</c>, as QSettings names them.</param>
    /// <returns>The value; list items are joined with <c>", "</c>.</returns>
    public string? Get(string key) =>
        _values.TryGetValue(key, out var items) ? (items.Length == 1 ? UnwrapByteArray(items[0]) : string.Join(", ", items)) : null;

    /// <param name="key">Section and key joined by <c>/</c>, as QSettings names them.</param>
    /// <returns>The items of a string list value; a scalar is a one-item list.</returns>
    public IReadOnlyList<string>? GetList(string key) =>
        _values.TryGetValue(key, out var items) ? (items is ["@Invalid()"] ? [] : items) : null;

    private static string UnescapeKey(string key)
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

    // unquoted commas make a QSettings string list
    private static string[] UnescapeValue(string value)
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

    private static string UnwrapByteArray(string value) =>
        value.StartsWith("@ByteArray(", StringComparison.Ordinal) && value.EndsWith(')')
            ? value["@ByteArray(".Length..^1]
            : value;
}
