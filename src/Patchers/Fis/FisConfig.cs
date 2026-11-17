// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using System.Xml.Linq;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>The tags FIS's tag configuration defines, with the tag group that lists each.</summary>
internal sealed record FisConfig(IReadOnlyList<FisTag> Tags)
{
    public const string ConfigPath = "Interface/ItemSorter/FIS (FallUI Item Sorter).xml";
    public const string CategoriesPath = "Interface/ItemSorter/FIS/FIS Categories.xml";
    public const string TranslationPath = "Interface/ItemSorter/FIS/Translation/FISCategories_en.txt";

    /// <returns>Null when FIS is not installed, or its tags are not wrapped in square brackets.</returns>
    public static FisConfig? Load(IModlistContext modlist)
    {
        if (Read(modlist, ConfigPath) is not { } config
            || (string?)config.Element("config")?.Attribute("tagWrapper") != "SQUARE_BRACKET")
        {
            return null;
        }
        var names = Translations(modlist);
        var groups = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in Read(modlist, CategoriesPath)?.Element("taggroups")?.Elements("taggroup") ?? [])
        {
            var name = Name((string?)group.Attribute("name") ?? (string?)group.Attribute("id") ?? "", names);
            foreach (var tag in ((string?)group.Attribute("tags") ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                groups.TryAdd(tag, name);
            }
        }
        var tags = config.Element("tags")?.Elements("tag")
            .Select(t => (string?)t.Attribute("keyword"))
            .OfType<string>()
            .Where(k => k.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Select(k => new FisTag(k, groups.GetValueOrDefault(k)))
            .ToList() ?? [];
        return new FisConfig(tags);
    }

    private static XElement? Read(IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
        if (stream is null)
        {
            return null;
        }
        try
        {
            return XDocument.Load(stream).Root;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    // "«${Pistols}»" names the translation key $Pistols
    private static string Name(string raw, IReadOnlyDictionary<string, string> names)
    {
        var text = raw.Trim('«', '»');
        return text.StartsWith("${", StringComparison.Ordinal) && text.EndsWith('}', StringComparison.Ordinal)
            ? names.GetValueOrDefault("$" + text[2..^1]) ?? text[2..^1]
            : text;
    }

    private static Dictionary<string, string> Translations(IModlistContext modlist)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        using var stream = modlist.OpenFile(TranslationPath);
        if (stream is null)
        {
            return names;
        }
        using var reader = new StreamReader(stream, detectEncodingFromByteOrderMarks: true);
        while (reader.ReadLine() is { } line)
        {
            if (line.IndexOf('\t', StringComparison.Ordinal) is > 0 and var tab)
            {
                names.TryAdd(line[..tab], line[(tab + 1)..]);
            }
        }
        return names;
    }
}

/// <param name="Keyword">The tag's name, written <c>[Keyword]</c> before an item's name.</param>
/// <param name="Group">The first tag group that lists it, translated.</param>
internal sealed record FisTag(string Keyword, string? Group)
{
    public string Text => $"[{Keyword}]";
}
