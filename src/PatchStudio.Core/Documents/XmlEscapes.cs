// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace PatchStudio.Core.Documents;

/// <summary>
/// Text XML 1.0 cannot hold, such as a name's control characters, written as <c>\uXXXX</c>; a backslash before another, before <c>u</c>
/// or before such a character is doubled, any other backslash stays as it is.
/// </summary>
public static class XmlEscapes
{
    public static string Escape(string text)
    {
        if (!text.Any(NeedsCare))
        {
            return text;
        }
        var escaped = new StringBuilder(text.Length + 8);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\\')
            {
                escaped.Append(i + 1 < text.Length && (text[i + 1] is '\\' or 'u' || !Holds(text, i + 1)) ? @"\\" : @"\");
            }
            else if (XmlConvert.IsXmlChar(c))
            {
                escaped.Append(c);
            }
            else if (i + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[i + 1], c))
            {
                escaped.Append(c).Append(text[++i]);
            }
            else
            {
                escaped.Append(CultureInfo.InvariantCulture, $@"\u{(int)c:X4}");
            }
        }
        return escaped.ToString();
    }

    // whether XML can hold the character there, alone or with the one after it
    private static bool Holds(string text, int at) =>
        XmlConvert.IsXmlChar(text[at]) || (at + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[at + 1], text[at]));

    public static string Unescape(string text)
    {
        if (!text.Contains('\\', StringComparison.Ordinal))
        {
            return text;
        }
        var plain = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '\\' || i + 1 == text.Length)
            {
                plain.Append(text[i]);
            }
            else if (text[i + 1] == '\\')
            {
                plain.Append('\\');
                i++;
            }
            else if (text[i + 1] == 'u' && i + 5 < text.Length
                && ushort.TryParse(text.AsSpan(i + 2, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
            {
                plain.Append((char)code);
                i += 5;
            }
            else
            {
                plain.Append('\\');
            }
        }
        return plain.ToString();
    }

    /// <summary>Escapes every attribute value and text node under the element, in place.</summary>
    public static void EscapeAll(XElement root) => Rewrite(root, Escape);

    /// <summary>Unescapes every attribute value and text node under the element, in place.</summary>
    public static void UnescapeAll(XElement root) => Rewrite(root, Unescape);

    private static void Rewrite(XElement root, Func<string, string> rewrite)
    {
        foreach (var attribute in root.DescendantsAndSelf().SelectMany(e => e.Attributes()))
        {
            attribute.Value = rewrite(attribute.Value);
        }
        foreach (var text in root.DescendantNodesAndSelf().OfType<XText>())
        {
            text.Value = rewrite(text.Value);
        }
    }

    private static bool NeedsCare(char c) => c == '\\' || !XmlConvert.IsXmlChar(c);
}
