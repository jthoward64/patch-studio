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
    /// <summary>What a config's name holds.</summary>
    public const string Tag = "_KID";

    private const string GroupKey = "ExclusiveGroup";

    private readonly List<KidLine> _lines = [];
    private readonly Dictionary<string, HashSet<KidKeyword>> _groups = [with(StringComparer.Ordinal)];
    private readonly ProblemLog _problems = new();

    // the installed lines as read, held so a framework opened again while these rules live shares them
    private readonly List<Parsed> _read = [];
    private readonly List<object> _files = [];

    /// <summary>The distribution lines in the order KID meets them.</summary>
    public IReadOnlyList<KidLine> Lines => _lines;

    /// <summary>Keyword sets of which a record holds one at most, merged by name.</summary>
    public IEnumerable<IReadOnlySet<KidKeyword>> ExclusiveGroups => _groups.Values;

    public IReadOnlyList<UnreadLines> Problems => _problems.Lines;

    /// <summary>Keywords KID creates, by lowercase editor ID, with the spelling it creates them with.</summary>
    public IReadOnlyDictionary<string, string> Created { get; private set; } = new Dictionary<string, string>();

    /// <summary>Every loose <c>*_KID*.ini</c> directly in the data folder, in byte order of its path.</summary>
    public static KidRules Read(IModlistContext modlist)
    {
        var rules = new KidRules();
        var entries = RootConfigs.List(modlist, Tag)
            .SelectMany(p => rules.Held(InstalledReads.Of(modlist, p, "kid file", "", () => SimpleIni.Read(modlist, p).ToList())))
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
                created.TryAdd(AsciiText.Lower(name.Text), name.Text);
            }
        }
        rules.Created = created;
        var createdKey = KidEditorIds.KeyOf(created);
        // an item's editor ID exists in game only through po3 Tweaks; races keep theirs
        var tweaks = modlist.FileExists(Po3Tweaks.Path);
        foreach (var (source, key, value) in entries)
        {
            if (key == GroupKey)
            {
                rules.ReadGroup(source, value, modlist, created);
            }
            else
            {
                rules.ReadLine(source, value, modlist, created, createdKey, tweaks);
            }
        }
        return rules;
    }

    // a line of an installed file is read once while the keywords KID creates and po3 Tweaks stay as they are
    private void ReadLine(RuleSource source, string value, IModlistContext modlist, IReadOnlyDictionary<string, string> created, string createdKey, bool tweaks)
    {
        var parsed = InstalledReads.Of(modlist, source.Path, "kid line", $"{source.Line}\n{tweaks}\n{value}\n{createdKey}", () => Parse(source, value, modlist, created, tweaks));
        _read.Add(parsed);
        if (parsed.Line is { } line)
        {
            _lines.Add(line);
        }
        foreach (var problem in parsed.Problems)
        {
            _problems.Add(problem, source.ToString());
        }
    }

    private sealed record Parsed(KidLine? Line, IReadOnlyList<UnreadReason> Problems);

    // an installed file's entries, held while these rules live
    private List<(RuleSource Source, string Key, string Value)> Held(List<(RuleSource Source, string Key, string Value)> file)
    {
        _files.Add(file);
        return file;
    }

    // keyword|Type|filters|traits|chance, fields untrimmed
    private static Parsed Parse(RuleSource source, string value, IModlistContext modlist, IReadOnlyDictionary<string, string> created, bool tweaks)
    {
        var fields = value.Split('|');
        if (fields.Length < 2 || KidTypes.RecordType(fields[1]) is not { } recordType)
        {
            return new Parsed(null, []);
        }
        if (Keyword(fields[0], modlist, created) is not { } keyword)
        {
            return new Parsed(null, [KidReference.Parse(fields[0], modlist) is KidReference.RuntimeId ? UnreadReason.Unsupported(Strings.RuntimeKeyword) : UnreadReason.Skipped(Strings.UnknownKeyword)]);
        }
        var filters = new KidFilterField(modlist, created, recordType, tweaks || recordType == "Race");
        try
        {
            if (filters.Read(Field(fields, 2)) is { } skipped)
            {
                return new Parsed(null, [skipped]);
            }
            var traits = KidTraitField.Read(Field(fields, 3), recordType);
            var rule = new Rule(
                new AllOf([new RecordTypeIs(recordType), .. Chance(Field(fields, 4)), .. traits, .. filters.Filter is { } filter ? [filter] : Array.Empty<RuleFilter>()]),
                [new AddKeyword(keyword.Ref)],
                source);
            return new Parsed(new KidLine(rule, keyword, recordType, filters.Required, filters.Mentions, filters.Needles, filters.SeesEffects), [.. RuleProblems.Of(rule)]);
        }
        catch (FormatException)
        {
            return new Parsed(null, [UnreadReason.Skipped(Strings.UnparsableValue)]);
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
            _problems.Add(UnreadReason.Skipped(Strings.EmptyExclusiveGroup), source.ToString());
            return;
        }
        // an ID that cannot be read throws, and the line with it (FormData.cpp:6-17)
        if (tokens.Any(t => KidReference.Parse(t[0] == '-' ? t[1..] : t, modlist) is null))
        {
            _problems.Add(UnreadReason.Skipped(Strings.UnparsableValue), source.ToString());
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
            KidReference.RuntimeId runtime when runtime.Resolve(modlist) is { } form && modlist.KeywordEditorId(form) is { Length: > 0 } => new KidKeyword(form, null),
            KidReference.Name { Text.Length: > 0 } name when modlist.FindKeyword(name.Text) is { } form => new KidKeyword(form, null),
            KidReference.Name { Text.Length: > 0 } name when created.TryGetValue(AsciiText.Lower(name.Text), out var spelling) => new KidKeyword(null, spelling),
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
