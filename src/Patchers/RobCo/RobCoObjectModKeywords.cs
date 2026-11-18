// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>
/// An object mod's keyword properties as RobCo changes them (object_omod.cpp): <c>removeOModPropertiesForm</c> drops every form property
/// naming a form (1475-1552), then <c>oModPropertiesToAdd</c> entries <c>keywords~form~add~KW</c> add one (1554-1699).
/// </summary>
internal static partial class RobCoObjectModKeywords
{
    public const string Remove = "removeOModPropertiesForm";

    public const string Add = "oModPropertiesToAdd";

    /// <summary>The keys a writer adds and removes an object mod's keywords with.</summary>
    public static readonly KeywordKeys Keys = new(Add, Remove, "keywords~form~add~{0}");

    /// <summary>The keyword changes of a line, and its entries that change anything else, kept as written.</summary>
    public static (IReadOnlyList<Change> Keywords, IReadOnlyList<Change> Others) Read(RobCoLineReader line)
    {
        var keywords = new List<Change>();
        var others = new List<Change>();
        var removedOthers = new List<string>();
        foreach (var entry in line.Text.List(Remove))
        {
            if (RobCoForms.Keyword(entry, line.Modlist) is { } keyword)
            {
                keywords.Add(new RemoveKeyword(new KeywordForm(keyword)));
            }
            else
            {
                removedOthers.Add(entry);
            }
        }
        var addedOthers = new List<string>();
        foreach (var entry in Entries(line.Text.Raw(Add)))
        {
            if (Added(entry, line) is { } keyword)
            {
                keywords.Add(new AddKeyword(new KeywordForm(keyword)));
            }
            else
            {
                addedOthers.Add(entry);
            }
        }
        if (removedOthers.Count > 0)
        {
            others.Add(new FrameworkAction(RobCoLineReader.Framework, Remove, string.Join(',', removedOthers)));
        }
        if (addedOthers.Count > 0)
        {
            others.Add(new FrameworkAction(RobCoLineReader.Framework, Add, string.Join(',', addedOthers)));
        }
        return (keywords, others);
    }

    // form,int and formid,float are joined before the list splits on commas (315-333)
    private static IEnumerable<string> Entries(string? raw) => raw is null
        ? []
        : PairType().Replace(FormInt().Replace(raw, "formint"), "pair").Split(',').Select(e => e.Trim()).Where(e => e.Length > 0);

    // keywords~form~add~KW, or formint with a fifth part it ignores (1590-1660); any other entry changes something else or nothing
    private static Mutagen.Bethesda.Plugins.FormKey? Added(string entry, RobCoLineReader line)
    {
        var parts = entry.Split('~').Select(p => p.Trim()).ToArray();
        var type = parts.Length >= 4 ? parts[1].ToUpperInvariant() : null;
        return parts.Length >= 4
            && parts[0].Equals("keywords", StringComparison.OrdinalIgnoreCase)
            && parts[2].Equals("add", StringComparison.OrdinalIgnoreCase)
            && (type == "FORM" || (type is "FORMINT" or "FORMIDINT" && parts.Length >= 5))
            ? RobCoForms.Keyword(parts[3], line.Modlist)
            : null;
    }

    [GeneratedRegex(@"form\s*,\s*int", RegexOptions.IgnoreCase)]
    private static partial Regex FormInt();

    [GeneratedRegex(@"form(?:id)?\s*,\s*float", RegexOptions.IgnoreCase)]
    private static partial Regex PairType();
}
