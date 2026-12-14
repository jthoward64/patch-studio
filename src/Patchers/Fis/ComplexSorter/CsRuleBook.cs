// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>
/// The Complex Sorter rules the data folder ships under <c>Complex Sorter/</c>, applied as its <c>DynamicPatcher</c> applies them:
/// prefilters, then rule sections in priority order with the first match deciding, then after-match sections, then the tag set.
/// </summary>
/// <remarks>
/// Plugins run at their default activation; Complex Sorter's own core plugin, which is not in the data folder, counts as active. A
/// record's own mod rules are read for its winning plugin and then its master, without the overrides between them.
/// </remarks>
internal sealed class CsRuleBook
{
    private const string Folder = "Complex Sorter/";
    private const string Core = "cpp_itemSorterTags";

    private readonly IModlistContext _modlist;
    private readonly CsLinks _links;
    private readonly List<CsPlugin> _active;
    private readonly Dictionary<string, CsIni?> _modRules = [with(StringComparer.OrdinalIgnoreCase)];
    private const int UsedSections = 10;

    private readonly CsTagSet _tags;
    private readonly Lazy<(Dictionary<string, List<(string Key, string Value)>> Rules, int Skipped)> _namingRules;

    private CsRuleBook(IModlistContext modlist, List<CsPlugin> active, CsTagSet tags, string tagSet, IReadOnlyList<string> tagSets)
    {
        (_modlist, _active, _tags, TagSet, TagSets) = (modlist, active, tags, tagSet, tagSets);
        _links = new CsLinks(modlist);
        _namingRules = new(NamingRegistry);
    }

    /// <summary>The tag set it tags with, by canonical name.</summary>
    public string TagSet { get; }

    /// <summary>Every tag set the active plugins and the data folder's tag configuration name, in order of name.</summary>
    public IReadOnlyList<string> TagSets { get; }

    /// <summary>Every tag its tag set can give, without brackets.</summary>
    public IEnumerable<string> Tags => _tags.Tags;

    /// <summary>Rules left out of active plugins, and naming rule lines, because PatchStudio cannot apply them.</summary>
    public int Skipped => _active.Sum(p => p.Skipped) + _namingRules.Value.Skipped;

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
        var active = new Activation(modlist, plugins).Active;
        var name = tagSet ?? active.LastOrDefault(p => p.UseTagSet is not null)?.UseTagSet ?? "FIS1";
        var data = Read(modlist, Folder + "Rules (Tag Configuration)/tags.ini");
        List<string> sets =
        [
            .. active.SelectMany(p => p.TagSets).Concat((data?.Sections ?? []).Select(s => CsNames.TagSet(s.Name))).Append("FIS1")
                .Where(s => s != CsTagSet.FallbackSet).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase),
        ];
        return new CsRuleBook(modlist, active, CsTagSet.Build(name, active, data), name, sets);
    }

    /// <summary>The tag Complex Sorter gives a record of any type, and the file of the rule that decided it; null for none.</summary>
    public (string Tag, string File)? Tag(IRecordContext record)
    {
        if (_links.For(record) is not { } item)
        {
            return null;
        }
        if (Sets(item, prefilter: true).Select(s => s.Decide(item, "")).FirstOrDefault(d => d is "IGNORE" or "KEEP") == "IGNORE")
        {
            return null;
        }
        var (ident, file) = ("", "");
        foreach (var set in Sets(item, prefilter: false))
        {
            if (set.Decide(item, ident) is { } decided)
            {
                (ident, file) = (decided, set.File);
                break;
            }
        }
        foreach (var set in Plugins(new CsSectionKey(CsPriority.AfterMatch, false, item.Signature)))
        {
            if (set.Decide(item, ident is "IGNORE" ? "" : ident) is { } decided)
            {
                (ident, file) = (decided, set.File);
            }
        }
        if (ident is "" or "IGNORE")
        {
            return null;
        }
        if (item.Signature == "ARMO" && (item.IsArmor ? "-armor" : "-clothes") is var variant && _tags.Has(ident + variant))
        {
            ident += variant;
        }
        return _tags.Resolve(ident) is { } tag ? (tag, file) : null;
    }

    // before-all plugins, plugins' rules for the item's mods, the mods' own rule files, before-main plugins, then main plugins
    private IEnumerable<CsRuleSet> Sets(CsRecord item, bool prefilter)
    {
        var type = item.Signature;
        return
        [
            .. Plugins(new CsSectionKey(CsPriority.BeforeAll, prefilter, type)),
            .. item.Sources.SelectMany(m => Plugins(new CsSectionKey(CsPriority.Mod, prefilter, type, m))),
            .. item.Sources.SelectMany(m => ModRules(m, prefilter, type)),
            .. Plugins(new CsSectionKey(CsPriority.BeforeMain, prefilter, type)),
            .. Plugins(new CsSectionKey(CsPriority.Main, prefilter, type)),
        ];
    }

    // later plugins first, so they override earlier ones of the same priority
    private IEnumerable<CsRuleSet> Plugins(CsSectionKey key) => Enumerable.Reverse(_active).Select(p => p.Set(key)).OfType<CsRuleSet>();

    private CsIni? ModFile(string mod)
    {
        if (!_modRules.TryGetValue(mod, out var ini))
        {
            _modRules[mod] = ini = Read(_modlist, $"{Folder}Rules (Mods)/{mod}.ini");
        }
        return ini;
    }

    private IEnumerable<CsRuleSet> ModRules(string mod, bool prefilter, string type)
    {
        var path = $"{Folder}Rules (Mods)/{mod}.ini";
        if (ModFile(mod) is not { } ini)
        {
            yield break;
        }
        foreach (var wanted in new[] { type, CsPath.AnyType })
        {
            foreach (var (name, lines) in ini.Sections)
            {
                var parts = name.Split(':').ToList();
                if (CsNames.Typed(parts) is var (isPrefilter, sectionType) && isPrefilter == prefilter && sectionType == wanted)
                {
                    var skipped = 0;
                    yield return CsRuleSet.Read(path, lines, wanted, ref skipped);
                }
            }
        }
    }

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

        private bool IsActive(string id)
        {
            if (_decided.TryGetValue(id, out var known))
            {
                return known;
            }
            _decided[id] = false;
            var plugin = plugins.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            return _decided[id] = plugin is { ActiveDefault: true }
                && Met(plugin.RequiredFiles, f => modlist.ActivePlugin(f) is not null)
                && Met(plugin.RequiredDataFiles, f => modlist.FileExists(f.Replace('\\', '/')))
                && Met(plugin.RequiredPlugins, IsActive);
        }

        // groups split by commas, any group whose "+"-joined requirements all hold will do; NOT: negates one
        private static bool Met(string requirement, Func<string, bool> holds) =>
            requirement.Trim().Length == 0
            || requirement.Split(',').Any(group => group.Split('+').Select(r => r.Trim()).All(r =>
                r.StartsWith("NOT:", StringComparison.Ordinal) ? !holds(r[4..].Trim()) : holds(r)));
    }
}
