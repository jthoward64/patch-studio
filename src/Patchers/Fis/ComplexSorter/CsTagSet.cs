// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A tag set's idents to final tags, with fallbacks between idents, as <c>ScriptConfiguration.readTags</c> builds them.</summary>
internal sealed class CsTagSet
{
    /// <summary>The section of fallbacks between idents, which is not a tag set of its own.</summary>
    public const string FallbackSet = "Fallbacks";

    private const int MaxFallbacks = 100;

    private readonly Dictionary<string, string> _tags;
    private readonly Dictionary<string, string> _fallbacks;

    private CsTagSet(Dictionary<string, string> tags, Dictionary<string, string> fallbacks) => (_tags, _fallbacks) = (tags, fallbacks);

    /// <summary>Every final tag, without its brackets.</summary>
    public IEnumerable<string> Tags => _tags.Values.Select(Keyword).Distinct(StringComparer.Ordinal);

    /// <param name="name">The active set's canonical name.</param>
    /// <param name="plugins">The active plugins, in registry order.</param>
    /// <param name="data">The data folder's <c>Rules (Tag Configuration)/tags.ini</c>; null when there is none.</param>
    public static CsTagSet Build(string name, IReadOnlyList<CsPlugin> plugins, CsIni? data) =>
        new(Read(name, plugins, data), Read(FallbackSet, plugins, data));

    public bool Has(string ident) => _tags.TryGetValue(ident, out var tag) && tag.Length > 0;

    /// <summary>The ident's tag, without its brackets, following fallbacks; null when none resolves.</summary>
    public string? Resolve(string ident) => Text(ident) is { } text ? Keyword(text) : null;

    /// <summary>The ident's final tag text as the set writes it, such as <c>[Pistol]</c>, following fallbacks; null when none resolves.</summary>
    public string? Text(string ident)
    {
        if (Has(ident))
        {
            return _tags[ident];
        }
        var current = ident;
        for (var i = 0; i < MaxFallbacks && _fallbacks.TryGetValue(current, out var next) && next.Length > 0; i++)
        {
            if (Has(next))
            {
                return _tags[next];
            }
            current = next;
        }
        return null;
    }

    // FIS2 is built on FIS1
    private static Dictionary<string, string> Read(string name, IReadOnlyList<CsPlugin> plugins, CsIni? data)
    {
        var tags = name == "FIS2" ? Read("FIS1", plugins, data) : [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var lines in plugins.SelectMany(p => p.TagSet(name)))
        {
            Overlay(tags, lines);
        }
        if (data?.Sections.FirstOrDefault(s => CsNames.TagSet(s.Name).Equals(name, StringComparison.OrdinalIgnoreCase)) is { Lines: { } own })
        {
            Overlay(tags, own);
        }
        return tags;
    }

    private static void Overlay(Dictionary<string, string> tags, IReadOnlyList<(string Key, string Value)> lines)
    {
        foreach (var (key, value) in lines)
        {
            tags[key] = value;
        }
    }

    // "[Melee]" is the FIS tag Melee
    private static string Keyword(string tag) => tag.Trim() is ['[', .. var inner, ']'] ? inner : tag.Trim();
}
