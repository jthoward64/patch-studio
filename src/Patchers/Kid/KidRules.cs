// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>The installed <c>_KID.ini</c> files read into rules, as KID 4.1 reads them (LookupConfigs.cpp, LookupForms.cpp, ExclusiveGroups.cpp).</summary>
internal sealed class KidRules
{
    public const string Framework = "kid";

    private const string GroupKey = "ExclusiveGroup";

    private readonly List<KidLine> _lines = [];
    private readonly Dictionary<string, HashSet<KidKeyword>> _groups = [with(StringComparer.Ordinal)];
    private readonly ProblemLog _problems = new();

    /// <summary>The distribution lines in the order KID meets them.</summary>
    public IReadOnlyList<KidLine> Lines => _lines;

    /// <summary>Keyword sets of which a record holds one at most, merged by name.</summary>
    public IEnumerable<IReadOnlySet<KidKeyword>> ExclusiveGroups => _groups.Values;

    public IReadOnlyList<string> Problems => _problems.Lines;

    /// <summary>Keywords KID creates, by lowercase editor ID, with the spelling it creates them with.</summary>
    public IReadOnlyDictionary<string, string> Created { get; private set; } = new Dictionary<string, string>();

    /// <summary>Every loose <c>*_KID*.ini</c> directly in the data folder, in byte order of its path.</summary>
    public static KidRules Read(IModlistContext modlist)
    {
        var rules = new KidRules();
        var entries = modlist.FilesUnder("")
            .Where(p => !p.Contains('/', StringComparison.Ordinal) && p.Contains("_KID", StringComparison.Ordinal) && p.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && modlist.IsLoose(p))
            .Order(StringComparer.Ordinal)
            .SelectMany(p => SimpleIni.Read(modlist, p))
            .ToList();
        var distribution = entries.Where(e => e.Key != GroupKey).ToList();
        var created = new Dictionary<string, string>(StringComparer.Ordinal);
        // a keyword field naming no loaded keyword creates one, before any filter is read (LookupForms.cpp:11-33)
        foreach (var (_, _, value) in distribution)
        {
            var fields = value.Split('|');
            if (fields.Length >= 2 && KidTypes.RecordType(fields[1]) is not null && fields[0].Length > 0
                && KidReference.Parse(fields[0], modlist) is KidReference.Name name && modlist.FindKeyword(name.Text) is null)
            {
                created.TryAdd(KidText.Lower(name.Text), name.Text);
            }
        }
        rules.Created = created;
        // an item's editor ID exists in game only through po3 Tweaks; races keep theirs
        var tweaks = modlist.FileExists("SKSE/Plugins/po3_Tweaks.dll");
        var plugins = modlist.LoadOrder.Select(p => p.FileName.String).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (source, key, value) in entries)
        {
            if (key == GroupKey)
            {
                rules.ReadGroup(source, value, modlist, created);
            }
            else
            {
                rules.ReadLine(source, value, modlist, plugins, created, tweaks);
            }
        }
        return rules;
    }

    // keyword|Type|filters|traits|chance, fields untrimmed
    private void ReadLine(RuleSource source, string value, IModlistContext modlist, IReadOnlySet<string> plugins, IReadOnlyDictionary<string, string> created, bool tweaks)
    {
        var fields = value.Split('|');
        if (fields.Length < 2 || KidTypes.RecordType(fields[1]) is not { } recordType)
        {
            return;
        }
        if (Keyword(fields[0], modlist, created) is not { } keyword)
        {
            _problems.Add(
                KidReference.Parse(fields[0], modlist) is KidReference.RuntimeId
                    ? "a keyword by runtime form ID, which depends on load order indexes, so the line is not reproduced"
                    : "a keyword KID cannot find or create, so it skips the line",
                source.ToString());
            return;
        }
        var filters = new KidFilterField(modlist, plugins, created, recordType, tweaks || recordType == "Race");
        try
        {
            if (filters.Read(Field(fields, 2)) is { } skipped)
            {
                _problems.Add(skipped, source.ToString());
                return;
            }
            var traits = KidTraitField.Read(Field(fields, 3), recordType);
            var rule = new Rule(
                new AllOf([new RecordTypeIs(recordType), .. Chance(Field(fields, 4)), .. traits, .. filters.Filter is { } filter ? [filter] : Array.Empty<RuleFilter>()]),
                [new AddKeyword(keyword.Ref)],
                source);
            _lines.Add(new KidLine(rule, keyword, recordType, filters.Required, filters.References, filters.Partials, filters.Needles));
            foreach (var problem in RuleProblems.Of(rule))
            {
                _problems.Add(problem, source.ToString());
            }
        }
        catch (FormatException)
        {
            _problems.Add("a value KID cannot parse, so it skips the line", source.ToString());
        }
    }

    // ExclusiveGroup = Name|kw,-kw: merged by name; removals after the line's additions (ExclusiveGroups.cpp:7-109)
    private void ReadGroup(RuleSource source, string value, IModlistContext modlist, IReadOnlyDictionary<string, string> created)
    {
        var parts = value.Split('|');
        if (parts.Length < 2 || parts[1].Length == 0 || parts[1].Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        var tokens = parts[1].Split(',');
        if (tokens.Any(t => t.Length == 0))
        {
            _problems.Add("an empty exclusive group entry, which KID cannot parse", source.ToString());
            return;
        }
        if (!_groups.TryGetValue(parts[0], out var group))
        {
            _groups[parts[0]] = group = [];
        }
        group.UnionWith(tokens.Where(t => t[0] != '-').Select(t => Keyword(t, modlist, created)).OfType<KidKeyword>());
        group.ExceptWith(tokens.Where(t => t[0] == '-').Select(t => Keyword(t[1..], modlist, created)).OfType<KidKeyword>());
    }

    // a loaded keyword by ID~Plugin or editor ID, else one KID creates; null for anything else (FormData.cpp:60-83)
    private static KidKeyword? Keyword(string text, IModlistContext modlist, IReadOnlyDictionary<string, string> created) =>
        KidReference.Parse(text, modlist) switch
        {
            KidReference.Form { Key: { } form } when modlist.KeywordEditorId(form) is { Length: > 0 } => new KidKeyword(form, null),
            KidReference.Name { Text.Length: > 0 } name when modlist.FindKeyword(name.Text) is { } form => new KidKeyword(form, null),
            KidReference.Name { Text.Length: > 0 } name when created.TryGetValue(KidText.Lower(name.Text), out var spelling) => new KidKeyword(null, spelling),
            _ => null,
        };

    // a percent; 100 when absent; rolled per keyword and form in a way not reproduced here
    private static IEnumerable<RuleFilter> Chance(string field)
    {
        if (field.Length == 0 || field.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }
        var percent = CNumbers.Stof(field).Value ?? throw new FormatException($"chance {field}");
        return percent >= 100 ? [] : percent <= 0 ? [new AnyOf([])] : [new Chance(percent)];
    }

    private static string Field(string[] fields, int index) => index < fields.Length ? fields[index] : "";
}
