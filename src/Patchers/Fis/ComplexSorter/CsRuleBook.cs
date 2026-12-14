// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>
/// The Complex Sorter rules the data folder ships under <c>Complex Sorter/</c>, applied for a task as its <c>DynamicPatcher</c> applies them:
/// prefilters, then rule sections in priority order with the first match deciding, then after-match sections; for item sorting then the tag
/// set. Rules of actions apply theirs along the way.
/// </summary>
/// <remarks>
/// Plugins run at their default activation; Complex Sorter's own core plugin, which is not in the data folder, counts as active. A
/// record's own mod rules are read for its winning plugin and then its master, without the overrides between them. Conditions read the record
/// as the load order leaves it, not as earlier actions of the run change it.
/// </remarks>
internal sealed class CsRuleBook
{
    private const string Folder = "Complex Sorter/";
    private const string Core = "cpp_itemSorterTags";

    private readonly IModlistContext _modlist;
    private readonly CsLinks _links;
    private readonly List<CsPlugin> _active;
    private readonly List<CsPlugin> _runnable;
    private readonly ConcurrentDictionary<string, CsIni?> _modFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(string Mod, string Task, bool Prefilter, string Type), IReadOnlyList<CsRuleSet>> _modRules = new();
    private const int UsedSections = 10;

    private readonly CsTagSet _tags;
    private readonly Lazy<(Dictionary<string, List<(string Key, string Value)>> Rules, int Skipped)> _namingRules;


    private CsRuleBook(IModlistContext modlist, CsTargets targets, List<CsPlugin> active, List<CsPlugin> runnable, CsTagSet tags, string tagSet, IReadOnlyList<string> tagSets)
    {
        (_modlist, Targets, _active, _runnable, _tags, TagSet, TagSets) = (modlist, targets, active, runnable, tags, tagSet, tagSets);
        _links = new CsLinks(modlist);
        _namingRules = new(NamingRegistry);
    }

    /// <summary>The tag set it tags with, by canonical name.</summary>
    public string TagSet { get; }

    /// <summary>Every tag set the active plugins and the data folder's tag configuration name, in order of name.</summary>
    public IReadOnlyList<string> TagSets { get; }

    /// <summary>Every tag its tag set can give, without brackets.</summary>
    public IEnumerable<string> Tags => _tags.Tags;

    /// <summary>The changes the runnable plugins' rules make, each with the plugin whose rule makes it, in registry order.</summary>
    public IEnumerable<(CsEdit Edit, CsPlugin Plugin)> Edits => _runnable.SelectMany(Edited);

    /// <summary>The plugins whose requirements are met, which a run may switch on whether or not they are on by default, in registry order.</summary>
    public IReadOnlyList<CsPlugin> Plugins => _runnable;

    /// <summary>Where the forms actions name are found.</summary>
    public CsTargets Targets { get; }

    /// <summary>The changes a plugin's rules make.</summary>
    public static IEnumerable<(CsEdit Edit, CsPlugin Plugin)> Edited(CsPlugin plugin) => plugin.Sets.SelectMany(s => s.Edits).Select(e => (e, plugin));

    /// <summary>Rules left out of the plugins a run may switch on, of every task, and naming rule lines, because PatchStudio cannot apply them.</summary>
    public int Skipped => _runnable.Sum(p => p.Skipped) + _namingRules.Value.Skipped;

    /// <summary>The entries Complex Sorter adds to a naming rule, by its editor ID or a section such as <c>_custom_INNR_guns</c>; null when none covers it.</summary>
    public IReadOnlyList<CsNamingEntry>? NamingRule(string rule)
    {
        var lines = Section(rule);
        if (lines is null)
        {
            return null;
        }
        var entries = new List<CsNamingEntry>();
        foreach (var (key, value) in lines)
        {
            if (key is "ADD_EMPTY_RULESET" or "MOVE_ASTERIX_TO_TOP" or "MODIFICATION_INSTRUCTIONS" || value is "KEEP" or "IGNORE" || value.StartsWith("SPECIAL:", StringComparison.Ordinal))
            {
                continue;
            }
            if (_tags.Text(value) is { } text)
            {
                entries.Add(new CsNamingEntry(key == "*" ? [] : [.. key.Split(',').Select(k => k.Trim()).Where(k => k.Length > 0)], text));
            }
        }
        return entries;
    }

    // a section that is only USE_SECTION=<other> reads the other's
    private List<(string Key, string Value)>? Section(string rule)
    {
        for (var i = 0; i < UsedSections; i++)
        {
            if (!_namingRules.Value.Rules.TryGetValue(rule, out var lines))
            {
                return null;
            }
            if (lines is not [("USE_SECTION", var used), ..] || used.Equals(rule, StringComparison.OrdinalIgnoreCase))
            {
                return lines;
            }
            rule = used;
        }
        return null;
    }

    // plugins' replacing sections, then the mods' own INNR_RULES in load order, then plugins' extending sections, each extension going first
    private (Dictionary<string, List<(string Key, string Value)>> Rules, int Skipped) NamingRegistry()
    {
        var rules = new Dictionary<string, List<(string Key, string Value)>>(StringComparer.OrdinalIgnoreCase);
        void Extend(string rule, IEnumerable<(string Key, string Value)> lines) =>
            rules[rule] = [.. lines, .. rules.GetValueOrDefault(rule) ?? []];
        foreach (var (rule, _, lines) in _active.SelectMany(p => p.NamingRules).Where(n => n.Replace))
        {
            rules[rule] = [.. lines];
        }
        foreach (var mod in _modlist.LoadOrder)
        {
            foreach (var (name, lines) in ModFile(mod.Name)?.Sections ?? [])
            {
                if (name.StartsWith("INNR_RULES:", StringComparison.OrdinalIgnoreCase))
                {
                    Extend(name[11..].Trim(), lines);
                }
            }
        }
        foreach (var (rule, _, lines) in _active.SelectMany(p => p.NamingRules).Where(n => !n.Replace))
        {
            Extend(rule, lines);
        }
        return (rules, rules.Values.Sum(l => l.Count(x => x.Key is "MOVE_ASTERIX_TO_TOP" or "MODIFICATION_INSTRUCTIONS")));
    }

    /// <param name="modlist">The modlist.</param>
    /// <param name="tagSet">The tag set to tag with, by canonical name; null for the one the active plugins choose.</param>
    /// <returns>Null when the data folder has no Complex Sorter plugins or mod rules.</returns>
    public static CsRuleBook? Load(IModlistContext modlist, string? tagSet = null)
    {
        var files = modlist.FilesUnder(Folder).Select(f => f.Replace('\\', '/')).ToList();
        if (files.Count == 0)
        {
            return null;
        }
        var plugins = Registry(files.Where(f => Directly(f, Folder + "Plugins/")).Select(f => Read(modlist, f) is { } ini ? CsPlugin.Read(f, ini) : null).OfType<CsPlugin>());
        var activation = new Activation(modlist, plugins);
        var active = activation.Active;
        var name = tagSet ?? active.LastOrDefault(p => p.UseTagSet is not null)?.UseTagSet ?? "FIS1";
        var data = Read(modlist, Folder + "Rules (Tag Configuration)/tags.ini");
        List<string> sets =
        [
            .. active.SelectMany(p => p.TagSets).Concat((data?.Sections ?? []).Select(s => CsNames.TagSet(s.Name))).Append("FIS1")
                .Where(s => s != CsTagSet.FallbackSet).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase),
        ];
        return new CsRuleBook(modlist, new CsTargets(modlist), active, activation.Runnable, CsTagSet.Build(name, active, data), name, sets);
    }

    /// <summary>The tag item sorting gives a record of any type, and the file of the rule that decided it; null for none.</summary>
    /// <param name="record">The record.</param>
    /// <param name="settings">The run's setting values by id; a plugin setting not among them takes its default.</param>
    public (string Tag, string File)? Tag(IRecordContext record, IReadOnlyDictionary<string, object> settings)
    {
        if (_links.For(record) is not { } item || Run(item, CsNames.ItemSorterTags, settings, _active, null) is not var (ident, file) || ident is "" or "IGNORE")
        {
            return null;
        }
        if (item.Signature == "ARMO" && (item.IsArmor ? "-armor" : "-clothes") is var variant && _tags.Has(ident + variant))
        {
            ident += variant;
        }
        return _tags.Resolve(ident) is { } tag ? (tag, file) : null;
    }

    /// <summary>
    /// The changes a plugin's rules make to a record, in the order they apply, each by the name of its Trait with the file of its rule: for
    /// each task the plugin serves, the plugin's rules run with the active plugins' and the mods' own, as switching it on would run them. A
    /// change naming a form the load order lacks is left undone.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="plugin">The plugin, one of <see cref="Plugins"/>.</param>
    /// <param name="settings">The run's setting values by id; a plugin setting not among them takes its default.</param>
    public IReadOnlyList<(string Trait, string File)> Actions(IRecordContext record, CsPlugin plugin, IReadOnlyDictionary<string, object> settings)
    {
        var applied = new List<(CsEdit Edit, CsRuleSet Set)>();
        if (_links.For(record) is { } item)
        {
            List<CsPlugin> running = [.. _runnable.Where(p => p == plugin || _active.Contains(p))];
            foreach (var task in plugin.Tasks)
            {
                _ = Run(item, task, settings, running, applied);
            }
        }
        return [.. applied.Where(a => a.Set.Plugin == plugin.Id && Targets.Of(a.Edit) is not null).Select(a => (a.Edit.Trait, a.Set.File))];
    }

    // the task's prefilters keep the record, the first set giving an ident decides, and after-match sets may change it; item sorting keeps
    // a record no prefilter decides, as Complex Sorter's own plugin would
    private (string Ident, string File)? Run(CsRecord item, string task, IReadOnlyDictionary<string, object> settings, List<CsPlugin> running, List<(CsEdit, CsRuleSet)>? applied)
    {
        var state = new CsState("", settings);
        var decided = Sets(item, task, running, prefilter: true).Select(s => s.Decide(item, state)).FirstOrDefault(d => d is "IGNORE" or "KEEP");
        if (task == CsNames.ItemSorterTags ? decided == "IGNORE" : decided != "KEEP")
        {
            return null;
        }
        var (ident, file) = ("", "");
        foreach (var set in Sets(item, task, running, prefilter: false))
        {
            if (set.Decide(item, state, applied) is { } found)
            {
                (ident, file) = (found, set.File);
                break;
            }
        }
        foreach (var set in Of(running, new CsSectionKey(task, CsPriority.AfterMatch, false, item.Signature)))
        {
            if (set.Decide(item, state with { Ident = ident is "IGNORE" ? "" : ident }, applied) is { } found)
            {
                (ident, file) = (found, set.File);
            }
        }
        return (ident, file);
    }

    // before-all plugins, plugins' rules for the item's mods, the mods' own rule files, before-main plugins, then main plugins
    private IEnumerable<CsRuleSet> Sets(CsRecord item, string task, List<CsPlugin> running, bool prefilter)
    {
        var type = item.Signature;
        return
        [
            .. Of(running, new CsSectionKey(task, CsPriority.BeforeAll, prefilter, type)),
            .. item.Sources.SelectMany(m => Of(running, new CsSectionKey(task, CsPriority.Mod, prefilter, type, m))),
            .. item.Sources.SelectMany(m => ModRules(m, task, prefilter, type)),
            .. Of(running, new CsSectionKey(task, CsPriority.BeforeMain, prefilter, type)),
            .. Of(running, new CsSectionKey(task, CsPriority.Main, prefilter, type)),
        ];
    }

    // later plugins first, so they override earlier ones of the same priority
    private static IEnumerable<CsRuleSet> Of(List<CsPlugin> running, CsSectionKey key) => Enumerable.Reverse(running).Select(p => p.Set(key)).OfType<CsRuleSet>();

    private CsIni? ModFile(string mod) => _modFiles.GetOrAdd(mod, m => Read(_modlist, $"{Folder}Rules (Mods)/{m}.ini"));

    // a section of the mod's own rule file names its task, item sorting when it names none
    private IReadOnlyList<CsRuleSet> ModRules(string mod, string task, bool prefilter, string type) =>
        _modRules.GetOrAdd((mod, task, prefilter, type), key =>
        {
            var path = $"{Folder}Rules (Mods)/{key.Mod}.ini";
            var sets = new List<CsRuleSet>();
            foreach (var wanted in new[] { key.Type, CsPath.AnyType })
            {
                foreach (var (name, lines) in ModFile(key.Mod)?.Sections ?? [])
                {
                    if (CsNames.Typed([.. name.Split(':')]) is var (named, isPrefilter, sectionType)
                        && (named ?? CsNames.ItemSorterTags).Equals(key.Task, StringComparison.OrdinalIgnoreCase) && isPrefilter == key.Prefilter && sectionType == wanted)
                    {
                        var skipped = 0;
                        sets.Add(CsRuleSet.Read(path, "", lines, new CsReading(wanted, null), ref skipped));
                    }
                }
            }
            return sets;
        });

    // special plugins first, then addons, then the rest, each in file name order
    private static List<CsPlugin> Registry(IEnumerable<CsPlugin> plugins)
    {
        var sorted = plugins.OrderBy(p => p.File, StringComparer.OrdinalIgnoreCase).DistinctBy(p => p.Id, StringComparer.OrdinalIgnoreCase).ToList();
        return [.. sorted.Where(p => p.Type == "special"), .. sorted.Where(p => p.Type == "addon"), .. sorted.Where(p => p.Type is not "special" and not "addon")];
    }

    private static bool Directly(string file, string folder) =>
        file.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && !file[folder.Length..].Contains('/', StringComparison.Ordinal)
        && file.EndsWith(".ini", StringComparison.OrdinalIgnoreCase);

    private static CsIni? Read(IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
        if (stream is null)
        {
            return null;
        }
        using var reader = new StreamReader(stream);
        return CsIni.Read(reader);
    }

    // a plugin runs when on by default and its requirements are met
    private sealed class Activation(IModlistContext modlist, List<CsPlugin> plugins)
    {
        private readonly Dictionary<string, bool> _decided = new(StringComparer.OrdinalIgnoreCase) { [Core] = true };

        public List<CsPlugin> Active => [.. plugins.Where(p => IsActive(p.Id))];

        /// <summary>The plugins whose requirements are met, on by default or not.</summary>
        public List<CsPlugin> Runnable => [.. plugins.Where(Met)];

        private bool IsActive(string id)
        {
            if (_decided.TryGetValue(id, out var known))
            {
                return known;
            }
            _decided[id] = false;
            var plugin = plugins.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            return _decided[id] = plugin is { ActiveDefault: true } && Met(plugin);
        }

        private bool Met(CsPlugin plugin) =>
            Met(plugin.RequiredFiles, f => modlist.ActivePlugin(f) is not null)
            && Met(plugin.RequiredDataFiles, f => modlist.FileExists(f.Replace('\\', '/')))
            && Met(plugin.RequiredPlugins, IsActive);

        // groups split by commas, any group whose "+"-joined requirements all hold will do; NOT: negates one
        private static bool Met(string requirement, Func<string, bool> holds) =>
            requirement.Trim().Length == 0
            || requirement.Split(',').Any(group => group.Split('+').Select(r => r.Trim()).All(r =>
                r.StartsWith("NOT:", StringComparison.Ordinal) ? !holds(r[4..].Trim()) : holds(r)));
    }
}
