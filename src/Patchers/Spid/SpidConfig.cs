// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>A line of an exclusive group: forms added to the group, or removed when <c>-</c> marks them.</summary>
internal sealed record SpidGroupLine(RuleSource Source, string Name, IReadOnlyList<(SpidReference Form, bool Removed)> Forms);

/// <summary>The installed SPID configs, parsed as text (LookupConfigs.cpp:94-159); forms are looked up later.</summary>
internal sealed class SpidConfig(SpidGame game)
{
    private readonly ProblemLog _problems = new();
    private readonly List<SpidEntry> _entries = [];
    private readonly List<SpidCarried> _carried = [];
    private readonly List<SpidGroupLine> _groups = [];

    /// <summary>Regular lines, file by file in byte order and each file's by key.</summary>
    public IReadOnlyList<SpidEntry> Entries => _entries;

    /// <summary>Linked, Death and ExclusiveGroup lines, kept as written.</summary>
    public IReadOnlyList<SpidCarried> Carried => _carried;

    /// <summary>Exclusive group lines in the order read.</summary>
    public IReadOnlyList<SpidGroupLine> Groups => _groups;

    public IReadOnlyList<string> Problems => _problems.Lines;

    public IReadOnlySet<string> ProblemFiles => _problems.Files;

    /// <summary>The build it was read for.</summary>
    public SpidGame Game => game;

    public static SpidConfig Read(IModlistContext modlist, SpidGame game)
    {
        var config = new SpidConfig(game);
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
            _carried.Add(new SpidCarried(source, key, value));
            Group(source, value);
            return;
        }
        var unprefixed = key.StartsWith("Global", StringComparison.Ordinal) ? key[6..] : key;
        if (unprefixed.StartsWith("Linked", StringComparison.Ordinal) || game.Unmodified(key).StartsWith("Death", StringComparison.Ordinal))
        {
            _carried.Add(new SpidCarried(source, key, value));
            _problems.Add(Strings.LinkedOrDeath, where);
            return;
        }
        if (SpidLineParser.Parse(key, value, source, game) is not { } entry)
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

    private IEnumerable<string> Undecided(SpidEntry entry)
    {
        if (entry.Chance < 1)
        {
            yield return Strings.ChanceRoll;
        }
        if (entry.Type == SpidType.Item && entry.Count.Min != entry.Count.Max)
        {
            yield return Strings.CountRange;
        }
        if (entry.Levels.Values)
        {
            yield return game.ValueFiltersProblem;
        }
        if (entry.Traits.Leveled is not null || entry.Traits.Dead is not null)
        {
            yield return Strings.LeveledOrDead;
        }
    }
}
