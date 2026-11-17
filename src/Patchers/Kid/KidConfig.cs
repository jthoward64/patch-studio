// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kid;

/// <summary>The installed <c>_KID.ini</c> files, read as KID 4.1 reads them (<c>src/LookupConfigs.cpp</c>).</summary>
internal sealed class KidConfig
{
    private const int ProblemExamples = 20;
    private const string Unevaluated = "filters this reproduction does not evaluate (absolute form IDs, unreadable plugin names, model paths)";

    private readonly List<KidRule> _rules = [];
    private readonly List<IReadOnlySet<KidKeyword>> _groups = [];
    private readonly Dictionary<string, (int Count, List<string> Examples)> _problems = [];

    public IReadOnlyList<KidRule> Rules => _rules;

    /// <summary>Keyword sets of which a record holds one at most.</summary>
    public IReadOnlyList<IReadOnlySet<KidKeyword>> ExclusiveGroups => _groups;

    public IReadOnlyList<string> Problems =>
        [.. _problems.Select(p => $"{p.Key}: {p.Value.Count} lines, such as {string.Join("; ", p.Value.Examples)}")];

    /// <summary>Every <c>Data\\*_KID.ini</c>, sorted by path as KID sorts them.</summary>
    public static KidConfig Read(IModlistContext modlist)
    {
        var config = new KidConfig();
        var lines = new List<(string Source, string Key, string Value)>();
        foreach (var path in modlist.FilesUnder("")
            .Where(p => !p.Contains('/', StringComparison.Ordinal) && p.EndsWith("_KID.ini", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal))
        {
            using var stream = modlist.OpenFile(path)!;
            using var reader = new StreamReader(stream);
            var number = 0;
            while (reader.ReadLine() is { } raw)
            {
                number++;
                var line = raw.Trim();
                if (line.Length == 0 || line[0] is ';' or '#' or '[' || line.IndexOf('=', StringComparison.Ordinal) is not (> 0 and var equals))
                {
                    continue;
                }
                lines.Add(($"{path}:{number}", line[..equals].Trim(), line[(equals + 1)..].Trim()));
            }
        }

        // KID resolves a filter naming a keyword it creates, so collect those first
        var created = lines.Where(l => !IsGroup(l.Key))
            .Select(l => l.Value.Split('|')[0].Trim())
            .Where(k => !k.Contains('~', StringComparison.Ordinal) && modlist.FindKeyword(k) is null)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (source, key, value) in lines)
        {
            if (IsGroup(key))
            {
                config.ReadGroup(value, modlist, created);
            }
            else
            {
                config.ReadRule(source, value, modlist, created);
            }
        }
        return config;
    }

    private static bool IsGroup(string key) => key.Equals("ExclusiveGroup", StringComparison.OrdinalIgnoreCase);

    // ExclusiveGroup = Name|kw1,kw2
    private void ReadGroup(string value, IModlistContext modlist, HashSet<string> created)
    {
        var parts = value.Split('|');
        if (parts.Length < 2)
        {
            return;
        }
        var members = parts[1].Split(',').Select(k => k.Trim()).Where(k => k.Length > 0 && k[0] != '-')
            .Select(k => Keyword(k, modlist, created)).OfType<KidKeyword>().ToHashSet();
        if (members.Count > 1)
        {
            _groups.Add(members);
        }
    }

    // keyword|Type|filters|traits|chance
    private void ReadRule(string source, string value, IModlistContext modlist, HashSet<string> created)
    {
        var fields = value.Split('|').Select(f => f.Trim()).ToArray();
        if (fields.Length < 2 || KidTypes.RecordType(fields[1]) is not { } recordType)
        {
            Problem("unknown record type, which KID ignores", source);
            return;
        }
        if (Keyword(fields[0], modlist, created) is not { } keyword)
        {
            Problem("keyword given as a bare form ID, which KID reads as a runtime ID, or in an unreadable plugin name", source);
            return;
        }
        if (Field(fields, 4) is { } chance && (!float.TryParse(chance, NumberStyles.Float, CultureInfo.InvariantCulture, out var percent) || percent < 100))
        {
            Problem("chance below 100, rolled per item at runtime", source);
            return;
        }
        Func<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter, bool>? traits = null;
        if (Field(fields, 3) is { } traitField)
        {
            traits = KidTraits.Parse(fields[1], [.. traitField.Split(',').Select(t => t.Trim()).Where(t => t.Length > 0)]);
            if (traits is null)
            {
                Problem("traits this reproduction does not evaluate", source);
                return;
            }
        }
        if (Filters(Field(fields, 2), modlist, created, out var reason) is not { } filters)
        {
            Problem(reason!, source);
            return;
        }
        _rules.Add(new KidRule(keyword, recordType, filters, traits));
    }

    private static string? Field(string[] fields, int index) =>
        index < fields.Length && fields[index].Length > 0 && !fields[index].Equals("NONE", StringComparison.OrdinalIgnoreCase) ? fields[index] : null;

    private static KidKeyword? Keyword(string text, IModlistContext modlist, HashSet<string> created)
    {
        if (Form(text) is { } form)
        {
            return new KidKeyword(form, null);
        }
        if (IsHex(text) || text.Contains('~', StringComparison.Ordinal))
        {
            return null;
        }
        return modlist.FindKeyword(text) is { } found ? new KidKeyword(found, null) : new KidKeyword(null, created.TryGetValue(text, out var id) ? id : text);
    }

    private static KidFilters? Filters(string? field, IModlistContext modlist, HashSet<string> created, out string? reason)
    {
        reason = null;
        if (field is null)
        {
            return KidFilters.None;
        }
        var groups = new List<IReadOnlyList<KidEntry>>();
        var any = new List<KidEntry>();
        foreach (var entry in field.Split(',').Select(e => e.Trim()).Where(e => e.Length > 0))
        {
            if (entry.Contains('+', StringComparison.Ordinal))
            {
                var members = entry.Split('+').Select(m => m.Trim()).Where(m => m.Length > 0).Select(m => Entry(m, modlist, created)).ToList();
                if (members.Any(m => m is null))
                {
                    reason = Unevaluated;
                    return null;
                }
                groups.Add([.. members.OfType<KidEntry>()]);
            }
            else if (Entry(entry, modlist, created) is { } parsed)
            {
                any.Add(parsed);
            }
            else
            {
                reason = Unevaluated;
                return null;
            }
        }
        return new KidFilters(groups, any);
    }

    private static KidEntry? Entry(string text, IModlistContext modlist, HashSet<string> created)
    {
        var negated = text is ['-', ..];
        var rest = negated ? text[1..] : text;
        var partial = rest is ['*', ..];
        rest = partial ? rest[1..] : rest;
        if (partial)
        {
            return new KidEntry(new PartialString(rest), negated, true);
        }
        KidFilter? filter = rest switch
        {
            _ when Form(rest) is { } form => new FormFilter(form),
            _ when IsHex(rest) || rest.Contains('~', StringComparison.Ordinal) => null,
            _ when rest.EndsWith(".nif", StringComparison.OrdinalIgnoreCase) => null,
            // KID recognises a plugin only by a lower-case extension
            _ when rest.EndsWith(".esp", StringComparison.Ordinal) || rest.EndsWith(".esm", StringComparison.Ordinal) || rest.EndsWith(".esl", StringComparison.Ordinal)
                => new PluginFilter(rest),
            _ when modlist.FindKeyword(rest) is { } keyword => new FormFilter(keyword),
            _ when created.Contains(rest) => new RuntimeKeywordFilter(rest),
            _ => new ExactString(rest),
        };
        return filter is null ? null : new KidEntry(filter, negated, false);
    }

    // 0xID~Plugin; a plugin name Mutagen cannot read is one no loaded plugin has
    private static FormKey? Form(string text) =>
        text.Split('~') is [var id, var plugin]
        && uint.TryParse(Hex(id), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var local)
        && ModKey.TryFromNameAndExtension(plugin.Trim()) is { } key
            ? new FormKey(key, local)
            : null;

    private static bool IsHex(string text) => Hex(text) is { Length: > 0 } hex && hex.All(char.IsAsciiHexDigit);

    private static string Hex(string text) => text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? text[2..] : text;

    private void Problem(string reason, string source)
    {
        if (!_problems.TryGetValue(reason, out var problem))
        {
            _problems[reason] = problem = (0, []);
        }
        if (problem.Examples.Count < ProblemExamples)
        {
            problem.Examples.Add(source);
        }
        _problems[reason] = (problem.Count + 1, problem.Examples);
    }
}
