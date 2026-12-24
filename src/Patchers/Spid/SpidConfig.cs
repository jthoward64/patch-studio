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
    private readonly List<(UnreadReason Reason, string Where)> _noted = [];
    private readonly List<SpidEntry> _entries = [];
    private readonly List<SpidCarried> _carried = [];
    private readonly List<SpidGroupLine> _groups = [];

    // each installed file's config as read, held so a framework opened again while this config lives shares them
    private readonly List<SpidConfig> _files = [];

    // each regular line's forms looked up, worked out once for a file's config
    private IReadOnlyList<SpidResolved?>? _resolved;

    /// <summary>Regular lines, file by file in byte order and each file's by key.</summary>
    public IReadOnlyList<SpidEntry> Entries => _entries;

    /// <summary>Linked, Death and ExclusiveGroup lines, kept as written.</summary>
    public IReadOnlyList<SpidCarried> Carried => _carried;

    /// <summary>Exclusive group lines in the order read.</summary>
    public IReadOnlyList<SpidGroupLine> Groups => _groups;

    public IReadOnlyList<UnreadLines> Problems => _problems.Lines;

    /// <summary>The build it was read for.</summary>
    public SpidGame Game => game;

    public static SpidConfig Read(IModlistContext modlist, SpidGame game)
    {
        var config = new SpidConfig(game);
        foreach (var path in SpidFiles.List(modlist))
        {
            var file = InstalledReads.Of(modlist, path, "spid file", game.GetType().Name, () => ReadFile(modlist, path, game));
            config._files.Add(file);
            config._entries.AddRange(file._entries);
            config._carried.AddRange(file._carried);
            config._groups.AddRange(file._groups);
            foreach (var (reason, where) in file._noted)
            {
                config.Note(reason, where);
            }
        }
        return config;
    }

    /// <summary>Each regular line with its forms looked up, in the order of <see cref="Entries"/>; null for a line SPID drops.</summary>
    /// <param name="modlist">The modlist the forms are looked up in.</param>
    public IEnumerable<SpidResolved?> Resolved(IModlistContext modlist) => _files.SelectMany(f => f.ResolvedOnce(modlist));

    private IReadOnlyList<SpidResolved?> ResolvedOnce(IModlistContext modlist) =>
        Volatile.Read(ref _resolved) ?? Interlocked.CompareExchange(ref _resolved, [.. _entries.Select(e => SpidResolved.Resolve(e, modlist, game))], null) ?? _resolved;

    private static SpidConfig ReadFile(IModlistContext modlist, string path, SpidGame game)
    {
        var config = new SpidConfig(game);
        foreach (var (source, key, value) in SimpleIni.Read(modlist, path))
        {
            config.Add(source, key, SpidText.Sanitize(value));
        }
        return config;
    }

    private void Note(UnreadReason reason, string where)
    {
        _problems.Add(reason, where);
        _noted.Add((reason, where));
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
            Note(UnreadReason.Unsupported(Strings.LinkedOrDeath), where);
            return;
        }
        if (SpidLineParser.Parse(key, value, source, game) is not { } entry)
        {
            Note(UnreadReason.Skipped(Strings.UnreadableLine), where);
            return;
        }
        _entries.Add(entry);
        foreach (var reason in Undecided(entry))
        {
            Note(reason, where);
        }
    }

    // ExclusiveGroup = Name|Form,-Form (ExclusiveGroups.cpp:24-64)
    private void Group(RuleSource source, string value)
    {
        var sections = value.Split('|');
        if (sections.Length != 2 || sections[1].Length == 0)
        {
            Note(UnreadReason.Skipped(Strings.UnreadableLine), source.ToString());
            return;
        }
        List<(SpidReference, bool)> forms = [];
        foreach (var piece in sections[1].Split(','))
        {
            var removed = piece.StartsWith('-', StringComparison.Ordinal);
            if (SpidReference.Parse(removed ? piece[1..] : piece) is not { } reference)
            {
                Note(UnreadReason.Skipped(Strings.UnreadableLine), source.ToString());
                return;
            }
            forms.Add((reference, removed));
        }
        _groups.Add(new SpidGroupLine(source, sections[0], forms));
    }

    private IEnumerable<UnreadReason> Undecided(SpidEntry entry)
    {
        if (entry.Type == SpidType.Item && entry.Count.Min != entry.Count.Max)
        {
            yield return UnreadReason.Random(Strings.CountRange);
        }
        if (entry.Levels.Values)
        {
            yield return UnreadReason.Unsupported(game.ValueFiltersProblem);
        }
        if (entry.Traits.Leveled is not null || entry.Traits.Dead is not null)
        {
            yield return UnreadReason.Unsupported(Strings.LeveledOrDead);
        }
    }
}
