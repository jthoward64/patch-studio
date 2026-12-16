// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A Complex Sorter plugin file: its header, its rule sections and its tag sets.</summary>
internal sealed class CsPlugin
{
    private readonly Dictionary<CsSectionKey, CsRuleSet> _sets = [];
    private readonly List<(string Set, IReadOnlyList<(string Key, string Value)> Lines)> _tagSets = [];
    private readonly List<(string Rule, bool Replace, IReadOnlyList<(string Key, string Value)> Lines)> _namingRules = [];
    private readonly Lazy<HashSet<(string Task, string RecordType)>> _changes;

    private CsPlugin(string file, CsIni ini, CsChoices choices)
    {
        File = file;
        string Header(string key) => ini.Get("Plugin", key) ?? "";
        Id = Header("id");
        Name = Header("name") is { Length: > 0 } name ? name : Id;
        Description = Header("desc") is { Length: > 0 } desc ? desc : null;
        Type = Header("type");
        Task = (ini.Get("Plugin", "task") ?? CsNames.ItemSorterTags).Split(':')[0].Trim();
        Settings = CsSetting.Read(Id, ini.Section("PluginSettings") is { Count: > 0 } own ? own : ini.Section("Settings"), choices);
        ActiveDefault = Header("activeDefault").Equals("true", StringComparison.OrdinalIgnoreCase);
        RequiredPlugins = Header("requiredPlugins");
        RequiredFiles = Header("requiredFiles");
        RequiredDataFiles = Header("requiredDataFiles");
        UseTagSet = Header("useTagSet") is { Length: > 0 } set ? CsNames.TagSet(set) : null;
        _changes = new(() => [.. _sets.Where(s => !s.Key.Prefilter && s.Value.Edits.Any()).Select(s => (s.Key.Task, s.Key.RecordType))]);
    }

    public string File { get; }

    public string Id { get; }

    /// <summary>Its own name for itself; its ID when it gives none.</summary>
    public string Name { get; }

    /// <summary>Its own description of itself; null when it gives none.</summary>
    public string? Description { get; }

    /// <summary>The task its sections serve when they name none.</summary>
    public string Task { get; }

    public IReadOnlyList<CsSetting> Settings { get; }

    /// <summary><c>special</c> and <c>addon</c> plugins are registered before the others.</summary>
    public string Type { get; }

    public bool ActiveDefault { get; }

    public string RequiredPlugins { get; }

    public string RequiredFiles { get; }

    public string RequiredDataFiles { get; }

    /// <summary>The tag set it asks for, by its canonical name; null when it names none.</summary>
    public string? UseTagSet { get; }

    /// <summary>Rules left out because PatchStudio cannot apply them.</summary>
    public int Skipped { get; private set; }

    /// <summary>Its sections for naming rules, by the rule's editor ID, in file order; a replacing one sets the rule's lines, an extending one goes before them.</summary>
    public IEnumerable<(string Rule, bool Replace, IReadOnlyList<(string Key, string Value)> Lines)> NamingRules => _namingRules;

    /// <summary>Every rule set it has, of every task.</summary>
    public IEnumerable<CsRuleSet> Sets => _sets.Values;

    /// <summary>Every rule set it has, with what its section name says of it.</summary>
    public IEnumerable<KeyValuePair<CsSectionKey, CsRuleSet>> Keyed => _sets;

    /// <summary>The tasks its rule sections serve.</summary>
    public IEnumerable<string> Tasks => _sets.Keys.Select(k => k.Task).Distinct(StringComparer.Ordinal);

    /// <summary>Whether its own rules for a task change records of a type, by signature.</summary>
    public bool Changes(string task, string recordType) => _changes.Value.Contains((task, recordType));

    /// <summary>The signatures of the records its rule sections sort.</summary>
    public IEnumerable<string> RecordTypes => _sets.Keys.Select(k => k.RecordType).Distinct(StringComparer.Ordinal);

    /// <summary>Its sections for a tag set, by canonical name, in file order.</summary>
    /// <summary>The tag sets it writes to, by canonical name.</summary>
    public IEnumerable<string> TagSets => _tagSets.Select(t => t.Set).Distinct(StringComparer.Ordinal);

    public IEnumerable<IReadOnlyList<(string Key, string Value)>> TagSet(string set) => _tagSets.Where(t => t.Set == set).Select(t => t.Lines);

    /// <param name="file">The file, relative to the data folder, or to xEdit's <c>Edit Scripts</c> for one of Complex Sorter's own.</param>
    /// <param name="ini">Its contents.</param>
    /// <param name="choices">What the user chose in Complex Sorter.</param>
    /// <returns>Null for a file without a plugin ID.</returns>
    public static CsPlugin? Read(string file, CsIni ini, CsChoices choices)
    {
        var plugin = new CsPlugin(file, ini, choices);
        if (plugin.Id.Length == 0)
        {
            return null;
        }
        var settings = plugin.Settings.DistinctBy(s => s.Id).ToDictionary(s => s.Id[(plugin.Id.Length + 1)..], StringComparer.Ordinal);
        var priority = CsSectionKey.Named(ini.Get("Plugin", "defaultRulesPriority") ?? "") ?? CsPriority.Main;
        // CSPluginSystem clamps it to a thousand either way
        var order = Math.Clamp(int.TryParse(ini.Get("Plugin", "defaultRulesPriorityMod"), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var mod) ? mod : 0, -1000, 1000);
        var skipped = 0;
        foreach (var (name, lines) in ini.Sections)
        {
            if (name.StartsWith("TagSet.", StringComparison.OrdinalIgnoreCase) || name.StartsWith("TagSet:", StringComparison.OrdinalIgnoreCase))
            {
                plugin._tagSets.Add((CsNames.TagSet(name[7..]), lines));
            }
            else if (name.StartsWith("INNR.", StringComparison.OrdinalIgnoreCase))
            {
                // INNR.<rule>.replace replaces, INNR.<rule>.extend and INNR.<rule> extend
                var rest = name[5..];
                var replace = rest.EndsWith(".replace", StringComparison.Ordinal);
                var rule = replace ? rest[..^8] : rest.EndsWith(".extend", StringComparison.Ordinal) ? rest[..^7] : rest;
                plugin._namingRules.Add((rule, replace, lines));
            }
            else if (CsSectionKey.Of(name, plugin.Task, priority, order) is { } key)
            {
                plugin._sets.TryAdd(key, CsRuleSet.Read(file, plugin.Id, ini, name, new CsReading(key.RecordType, settings), ref skipped));
            }
        }
        plugin.Skipped = skipped;
        return plugin;
    }
}
