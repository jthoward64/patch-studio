// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace PatchStudio.BodySlide;

/// <summary>Reads BodySlide's files as leniently as BodySlide does.</summary>
internal static partial class SliderXml
{
    /// <param name="open">Opens the file, again for a second try.</param>
    /// <param name="root">What its root element has to be called.</param>
    /// <returns>Null when BodySlide could not read it either, or it is another kind of file.</returns>
    public static XElement? Read(Func<Stream> open, string root)
    {
        try
        {
            return Parse(open, root);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or XmlException)
        {
            return null;
        }
    }

    private static XElement? Parse(Func<Stream> open, string root)
    {
        XElement? read;
        try
        {
            using var stream = open();
            read = XDocument.Load(stream).Root;
        }
        catch (XmlException)
        {
            using var text = new StreamReader(open());
            read = XDocument.Parse(BareAmpersand().Replace(Declaration().Replace(text.ReadToEnd(), ""), "&amp;")).Root;
        }
        return read?.Name.LocalName == root ? read : null;
    }

    public static bool Flag(this XElement element, string name, bool otherwise = false) => (string?)element.Attribute(name) switch
    {
        null => otherwise,
        var text when text.StartsWith("true", StringComparison.OrdinalIgnoreCase) || text == "1" => true,
        var text when text.StartsWith("false", StringComparison.OrdinalIgnoreCase) || text == "0" => false,
        _ => otherwise,
    };

    public static float Number(this XElement element, string name, float otherwise = 0) =>
        float.TryParse((string?)element.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && float.IsFinite(number) ? number : otherwise;

    /// <param name="path">Relative to a folder; either separator.</param>
    /// <returns>The path with forward slashes and no empty or relative parts; null when it is empty or leaves the folder.</returns>
    public static string? Within(string path)
    {
        if (Plain(path))
        {
            return path;
        }
        var parts = new List<string>();
        foreach (var part in path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Contains(':', StringComparison.Ordinal) || (part == ".." && parts.Count == 0))
            {
                return null;
            }
            if (part == "..")
            {
                parts.RemoveAt(parts.Count - 1);
            }
            else if (part != ".")
            {
                parts.Add(part);
            }
        }
        return parts.Count == 0 ? null : string.Join('/', parts);
    }

    // already as Within gives it: forward slashes, no empty, current, parent or drive parts
    private static bool Plain(ReadOnlySpan<char> path)
    {
        if (path.IsEmpty || path.ContainsAny('\\', ':'))
        {
            return false;
        }
        foreach (var part in path.Split('/'))
        {
            var name = path[part];
            if (name.IsEmpty || name is "." or "..")
            {
                return false;
            }
        }
        return true;
    }

    [GeneratedRegex(@"^\s*<\?xml.*?\?>", RegexOptions.Singleline)]
    private static partial Regex Declaration();

    [GeneratedRegex(@"&(?!(?:amp|lt|gt|quot|apos|#\d+|#x[0-9a-fA-F]+);)")]
    private static partial Regex BareAmpersand();
}
