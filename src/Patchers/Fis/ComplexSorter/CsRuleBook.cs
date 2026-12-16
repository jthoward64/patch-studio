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
/// as the project's Edits leave it, not as earlier actions of the run change it.
/// </remarks>
internal sealed class CsRuleBook
{
    private const string Folder = "Complex Sorter/";

    // Complex Sorter's own folder in xEdit's Edit Scripts
    private const string Tool = "M8r Complex Item Sorter/";
    private const string Core = "cpp_itemSorterTags";

    private readonly IModlistContext _modlist;
    private readonly Action<string, Exception> _unread;
    // by the modlist a Recipe reads through
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<IModlistContext, CsLinks> _links = [];
    private readonly List<CsPlugin> _active;
    private readonly List<CsPlugin> _runnable;
    private readonly ConcurrentDictionary<string, CsIni?> _ruleFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(string Path, string Task, bool Prefilter, string Type), IReadOnlyList<CsRuleSet>> _fileRules = new();

    // the running plugins' sections for a group, later plugins first, by the plugin a run switches on ("" for none) and the group
    private readonly ConcurrentDictionary<(string Running, string Task, string Type, bool Prefilter, bool AfterMatch), (CsSectionKey Key, CsRuleSet Set)[]> _pluginSets = new();
    private const int UsedSections = 10;

    private readonly CsTagSet _tags;
    private readonly Lazy<(Dictionary<string, List<(string Key, string Value)>> Rules, int Skipped)> _namingRules;


    private CsRuleBook(
        IModlistContext modlist, Action<string, Exception> unread, CsTargets targets, List<CsPlugin> active, List<CsPlugin> runnable, CsTagSet tags, string tagSet, IReadOnlyList<string> tagSets)
    {
        (_modlist, _unread, Targets, _active, _runnable, _tags, TagSet, TagSets) = (modlist, unread, targets, active, runnable, tags, tagSet, tagSets);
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

    /// <summary>One of <see cref="Plugins"/> by ID; null when the data folder lacks it or the load order does not meet its requirements.</summary>
    public CsPlugin? Plugin(string id) => _runnable.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether the plugin runs when Complex Sorter runs, switched on by the user or by default.</summary>
    public bool IsActive(CsPlugin plugin) => _active.Contains(plugin);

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
            foreach (var (name, lines) in RuleFile(ModFile(mod.Name))?.Sections ?? [])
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
    /// <param name="unread">Told of a file that fails to read, now or as rules are run, which is left out.</param>
    /// <param name="tagSet">The tag set to tag with, by canonical name; null for the one the user picked in Complex Sorter, else the active plugins choose.</param>
    /// <returns>Null when neither the data folder nor xEdit's Edit Scripts has Complex Sorter's files.</returns>
    public static CsRuleBook? Load(IModlistContext modlist, Action<string, Exception> unread, string? tagSet = null)
    {
        CsIni? Data(string path) => Read(path, modlist.OpenFile, unread);
        CsIni? Own(string path) => Read(path, modlist.OpenEditScript, unread);
        var files = modlist.FilesUnder(Folder).Select(f => f.Replace('\\', '/')).ToList();
        var own = modlist.EditScriptFiles(Tool + "Plugins").Select(f => f.Replace('\\', '/')).Where(f => Directly(f, Tool + "Plugins/")).ToList();
        if (files.Count == 0 && own.Count == 0)
        {
            return null;
        }
        var choices = new CsChoices(Own(Tool + "Rules (User)/settings.ini"));
        // a data folder plugin replaces Complex Sorter's own of the same file name
        var data = files.Where(f => Directly(f, Folder + "Plugins/")).ToList();
        var named = data.Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var read = data.Select(f => (File: f, Ini: Data(f))).Concat(own.Where(f => !named.Contains(Path.GetFileName(f))).Select(f => (File: f, Ini: Own(f))));
        var plugins = Registry(read.Select(f => f.Ini is { } ini ? CsPlugin.Read(f.File, ini, choices) : null).OfType<CsPlugin>());
        var activation = new Activation(modlist, plugins, choices);
        var active = activation.Active;
        var name = tagSet ?? choices.TagSet ?? active.LastOrDefault(p => p.UseTagSet is not null)?.UseTagSet ?? "FIS1";
        (CsIni? Default, CsIni? Data, CsIni? User) tags =
            (Own(Tool + "Rules (Default)/tags.ini"), Data(Folder + "Rules (Tag Configuration)/tags.ini"), Own(Tool + "Rules (User)/tags.ini"));
        List<string> sets =
        [
            .. active.SelectMany(p => p.TagSets).Concat(new[] { tags.Default, tags.Data, tags.User }.SelectMany(t => t?.Sections ?? []).Select(s => CsNames.TagSet(s.Name)))
                .Append("FIS1").Where(s => s != CsTagSet.FallbackSet).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase),
        ];
        return new CsRuleBook(modlist, unread, new CsTargets(modlist), active, activation.Runnable, CsTagSet.Build(name, active, tags), name, sets);
    }

    /// <summary>The tag item sorting gives a record of any type, and the rule that decided it; null for none.</summary>
    /// <param name="record">The record.</param>
    /// <param name="settings">The run's setting values by id; a plugin setting not among them takes its default.</param>
    /// <param name="seen">The modlist the record's links are read through, as <see cref="RecipeAsk.Modlist"/>.</param>
    public (string Tag, CsSource Source)? Tag(IRecordContext record, IReadOnlyDictionary<string, object> settings, IModlistContext seen)
    {
        if (Links(seen).For(record) is not { } item || Run(item, CsNames.ItemSorterTags, settings, ("", _active), null) is not ({ } ident and not ("" or "IGNORE"), { } source))
        {
            return null;
        }
        if (item.Signature == "ARMO" && (item.IsArmor ? "-armor" : "-clothes") is var variant && _tags.Has(ident + variant))
        {
            ident += variant;
        }
        return _tags.Resolve(ident) is { } tag ? (tag, source) : null;
    }

    /// <summary>
    /// The changes a plugin's rules make to a record, in the order they apply, each by the name of its Trait with the file of its rule: for
    /// each task the plugin serves, the plugin's rules run with the active plugins' and the mods' own, as switching it on would run them. A
    /// change naming a form the load order lacks is left undone.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="plugin">The plugin, one of <see cref="Plugins"/>.</param>
    /// <param name="settings">The run's setting values by id; a plugin setting not among them takes its default.</param>
    /// <param name="seen">The modlist the record's links are read through, as <see cref="RecipeAsk.Modlist"/>.</param>
    /// <param name="shown">The tag the item shows, without its brackets; item sorting goes on from an ident the tag set gives it, unless the
    /// ident its rules find already resolves to it.</param>
    public IReadOnlyList<(string Trait, string File)> Actions(
        IRecordContext record, CsPlugin plugin, IReadOnlyDictionary<string, object> settings, IModlistContext seen, string? shown = null)
    {
        var applied = new List<(CsEdit Edit, CsRuleSet Set)>();
        if (Links(seen).For(record) is { } item)
        {
            List<CsPlugin> running = [.. _runnable.Where(p => p == plugin || _active.Contains(p))];
            // a task its own rules change nothing of the record's type in needs no run
            foreach (var task in plugin.Tasks.Where(t => plugin.Changes(t, item.Signature)))
            {
                _ = Run(item, task, settings, (plugin.Id, running), applied, task == CsNames.ItemSorterTags ? shown : null);
            }
        }
        return [.. applied.Where(a => a.Set.Plugin == plugin.Id && Targets.Of(a.Edit) is not null).Select(a => (a.Edit.Trait, a.Set.File))];
    }

    private CsLinks Links(IModlistContext seen) => _links.GetValue(seen, static m => new CsLinks(m));

    // the task's prefilters keep the record, the first set giving an ident decides, and after-match sets may change it; without Complex
    // Sorter's own item sorting plugin, item sorting keeps a record no prefilter decides, as that plugin would
    // the ident with the rule giving it, null for none; the ident the shown tag stands for has no rule
    private (string Ident, CsSource? Source)? Run(
        CsRecord item, string task, IReadOnlyDictionary<string, object> settings, (string Key, List<CsPlugin> Plugins) running, List<(CsEdit, CsRuleSet)>? applied,
        string? shown = null)
    {
        var state = new CsState("", settings, Section);
        var decided = Sets(item, task, running, prefilter: true).Select(s => s.Decide(item, state)?.Ident).FirstOrDefault(d => d is "IGNORE" or "KEEP");
        if (task == CsNames.ItemSorterTags && !running.Plugins.Any(p => p.Id.Equals(Core, StringComparison.OrdinalIgnoreCase)) ? decided == "IGNORE" : decided != "KEEP")
        {
            return null;
        }
        var (ident, source) = ("", (CsSource?)null);
        foreach (var set in Sets(item, task, running, prefilter: false))
        {
            if (set.Decide(item, state, applied) is var (found, rule))
            {
                (ident, source) = (found, Source(found, set, rule));
                break;
            }
        }
        if (shown is not null && _tags.Resolve(ident) != shown && _tags.Direct(shown) is { } picked)
        {
            (ident, source) = (picked, null);
        }
        foreach (var set in Sets(item, task, running, prefilter: false, afterMatch: true))
        {
            if (set.Decide(item, state with { Ident = ident is "IGNORE" ? "" : ident }, applied) is var (found, rule))
            {
                (ident, source) = (found, Source(found, set, rule));
            }
        }
        return (ident, source);
    }

    private static CsSource Source(string ident, CsRuleSet set, CsRule rule) => new(ident, set.File, set.Section, rule.Line);

    // a group's sets as CustomRuleSets.getProccessingRuleSetsArray orders them: by priority, then priority(N), the highest first, then the
    // order they were read in, later plugins first; a plugin's sections for one mod and the rule files for one mod only for that mod's records
    private IEnumerable<CsRuleSet> Sets(CsRecord item, string task, (string Key, List<CsPlugin> Plugins) running, bool prefilter, bool afterMatch = false)
    {
        var type = item.Signature;
        var sources = item.Sources.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var candidates = _pluginSets.GetOrAdd((running.Key, task, type, prefilter, afterMatch), _ =>
        [
            .. Enumerable.Reverse(running.Plugins).SelectMany(p => p.Keyed.Where(k => k.Key.Task == task && k.Key.Prefilter == prefilter && k.Key.RecordType == type
                && (afterMatch ? k.Key.Priority == CsPriority.AfterMatch : k.Key.Priority != CsPriority.AfterMatch))).Select(k => (k.Key, k.Value)),
        ]);
        List<(CsSectionKey Key, CsRuleSet Set)> found = [.. candidates.Where(c => c.Key.Mod.Length == 0 || sources.Contains(c.Key.Mod))];
        if (!afterMatch)
        {
            var key = new CsSectionKey(task, CsPriority.ModRules, 0, prefilter, type);
            found.AddRange(item.Sources.SelectMany(m => FileRules(ModFile(m), task, prefilter, type)).Select(s => (key, s)));
            found.AddRange(item.Sources.SelectMany(m => FileRules(Tool + $"Rules (User)/{m}.ini", task, prefilter, type)).Select(s => (key with { Priority = CsPriority.UserMod }, s)));
            found.AddRange(FileRules(Tool + "Rules (User)/rules-processing.ini", task, prefilter, type).Select(s => (key with { Priority = CsPriority.User }, s)));
        }
        return found.Select((f, loaded) => (f.Key, f.Set, Loaded: loaded)).OrderBy(f => f.Key.Priority).ThenByDescending(f => f.Key.Order).ThenBy(f => f.Loaded).Select(f => f.Set);
    }

    // the data folder's rule file for a mod, else Complex Sorter's own
    private string ModFile(string mod) => _modlist.FileExists($"{Folder}Rules (Mods)/{mod}.ini") ? $"{Folder}Rules (Mods)/{mod}.ini" : $"{Tool}Rules (Mods)/{mod}.ini";

    private CsIni? RuleFile(string path) =>
        _ruleFiles.GetOrAdd(path, p => Read(p, p.StartsWith(Tool, StringComparison.Ordinal) ? _modlist.OpenEditScript : _modlist.OpenFile, _unread));

    // a rule file's sections for a task, item sorting when a section names none, the record type's then those for every type
    private IReadOnlyList<CsRuleSet> FileRules(string path, string task, bool prefilter, string type) =>
        _fileRules.GetOrAdd((path, task, prefilter, type), key =>
        {
            var sets = new List<CsRuleSet>();
            foreach (var wanted in new[] { key.Type, CsPath.AnyType })
            {
                if (RuleFile(key.Path) is not { } ini)
                {
                    continue;
                }
                foreach (var (name, _) in ini.Sections)
                {
                    if (CsNames.Typed([.. name.Split(':')]) is var (named, isPrefilter, sectionType)
                        && (named ?? CsNames.ItemSorterTags).Equals(key.Task, StringComparison.OrdinalIgnoreCase) && isPrefilter == key.Prefilter && sectionType == wanted)
                    {
                        var skipped = 0;
                        sets.Add(CsRuleSet.Read(key.Path, "", ini, name, new CsReading(wanted, null), ref skipped));
                    }
                }
            }
            return sets;
        });

    // special plugins first, then addons, then the rest, each in file name order
    private static List<CsPlugin> Registry(IEnumerable<CsPlugin> plugins)
    {
        var sorted = plugins.OrderBy(p => Path.GetFileName(p.File), StringComparer.OrdinalIgnoreCase).DistinctBy(p => p.Id, StringComparer.OrdinalIgnoreCase).ToList();
        return [.. sorted.Where(p => p.Type == "special"), .. sorted.Where(p => p.Type == "addon"), .. sorted.Where(p => p.Type is not "special" and not "addon")];
    }

    private static bool Directly(string file, string folder) =>
        file.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && !file[folder.Length..].Contains('/', StringComparison.Ordinal)
        && file.EndsWith(".ini", StringComparison.OrdinalIgnoreCase);

    // a file that fails to read, such as an archive entry that does not extract, is left out
    private static CsIni? Read(string path, Func<string, Stream?> open, Action<string, Exception> unread)
    {
        try
        {
            using var file = open(path);
            if (file is null)
            {
                return null;
            }
            using var reader = new StreamReader(file);
            return CsIni.Read(reader);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            unread(path, e);
            return null;
        }
    }

    // a plugin runs when the user switched it on in Complex Sorter, else when it is on by default, and its requirements are met; Complex
    // Sorter's own item sorting plugin counts as on where it is not found
    private sealed class Activation(IModlistContext modlist, List<CsPlugin> plugins, CsChoices choices)
    {
        private readonly Dictionary<string, bool> _decided = plugins.Any(p => p.Id.Equals(Core, StringComparison.OrdinalIgnoreCase))
            ? new(StringComparer.OrdinalIgnoreCase)
            : new(StringComparer.OrdinalIgnoreCase) { [Core] = true };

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
            return _decided[id] = plugin is not null && (choices.Active(plugin.Id) ?? plugin.ActiveDefault) && Met(plugin);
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
