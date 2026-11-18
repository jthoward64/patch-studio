// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>A line of an exclusive group: forms added to the group, or removed when <c>-</c> marks them.</summary>
internal sealed record SpidGroupLine(RuleSource Source, string Name, IReadOnlyList<(SpidReference Form, bool Removed)> Forms);

/// <summary>The installed SPID configs, parsed as text (LookupConfigs.cpp:94-159); forms are looked up later.</summary>
internal sealed class SpidConfig
{
    private readonly ProblemLog _problems = new();
    private readonly List<SpidEntry> _entries = [];
    private readonly List<SpidCarried> _carried = [];
    private readonly List<SpidGroupLine> _groups = [];

    /// <summary>Regular lines, file by file in byte order and each file's by key.</summary>
    public IReadOnlyList<SpidEntry> Entries => _entries;

    /// <summary>Linked and Death lines, kept as written.</summary>
    public IReadOnlyList<SpidCarried> Carried => _carried;

    /// <summary>Exclusive group lines in the order read.</summary>
    public IReadOnlyList<SpidGroupLine> Groups => _groups;

    public IReadOnlyList<string> Problems => _problems.Lines;

    public static SpidConfig Read(IModlistContext modlist)
    {
        var config = new SpidConfig();
        foreach (var (source, key, value) in SpidFiles.List(modlist).SelectMany(p => SimpleIni.Read(modlist, p)))
        {
            config.Add(source, key, SpidText.Sanitize(value));
        }
        return config;
    }

    // ExclusiveGroup, then Linked, then Death, then a regular type (LookupConfigs.cpp:124-138)
    private void Add(RuleSource source, string key, string value)
    {
        var where = source.ToString();
        if (key == "ExclusiveGroup")
        {
            Group(source, value);
            return;
        }
        var unprefixed = key.StartsWith("Global", StringComparison.Ordinal) ? key[6..] : key;
        if (unprefixed.StartsWith("Linked", StringComparison.Ordinal) || (key.StartsWith("Final", StringComparison.Ordinal) ? key[5..] : key).StartsWith("Death", StringComparison.Ordinal))
        {
            _carried.Add(new SpidCarried(source, key, value));
            _problems.Add("a linked or death distribution, carried as written and not simulated", where);
            return;
        }
        if (SpidLineParser.Parse(key, value, source) is not { } entry)
        {
            return;
        }
        _entries.Add(entry);
        foreach (var reason in Undecided(entry))
        {
            _problems.Add(reason, where);
        }
    }

    // ExclusiveGroup = Name|Form,-Form (ExclusiveGroups.cpp:24-64)
    private void Group(RuleSource source, string value)
    {
        var sections = value.Split('|');
        if (sections.Length != 2 || sections[1].Length == 0)
        {
            return;
        }
        List<(SpidReference, bool)> forms = [];
        foreach (var piece in sections[1].Split(','))
        {
            var removed = piece.StartsWith('-', StringComparison.Ordinal);
            if (SpidReference.Parse(removed ? piece[1..] : piece) is not { } reference)
            {
                return;
            }
            forms.Add((reference, removed));
        }
        _groups.Add(new SpidGroupLine(source, sections[0], forms));
    }

    private static IEnumerable<string> Undecided(SpidEntry entry)
    {
        if (entry.Chance < 1)
        {
            yield return "a chance roll, made per actor in game, so not simulated";
        }
        if (entry.Type == SpidType.Item && entry.Count.Min != entry.Count.Max)
        {
            yield return "a count range, rolled per actor in game, so not simulated";
        }
        if (entry.Levels.Skills)
        {
            yield return "skill filters, which come from class and level in game, so not simulated";
        }
        if (entry.Traits.Leveled is not null || entry.Traits.Dead is not null)
        {
            yield return "a leveled or dead trait, which is the actor's, so not simulated";
        }
        if (entry.Type is not (SpidType.Keyword or SpidType.Item or SpidType.Form))
        {
            yield return $"{entry.Type} distributions, carried as written and not simulated yet";
        }
    }
}
