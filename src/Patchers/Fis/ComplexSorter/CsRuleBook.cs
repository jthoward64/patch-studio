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
    private readonly List<CsPlugin> _active;
    private readonly Dictionary<string, CsIni?> _modRules = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly CsTagSet _tags;

    private CsRuleBook(IModlistContext modlist, List<CsPlugin> active, CsTagSet tags) => (_modlist, _active, _tags) = (modlist, active, tags);

    /// <summary>Every tag its tag set can give, without brackets.</summary>
    public IEnumerable<string> Tags => _tags.Tags;

    /// <summary>Rules left out of active plugins because PatchStudio cannot apply them.</summary>
    public int Skipped => _active.Sum(p => p.Skipped);

    /// <returns>Null when the data folder has no Complex Sorter plugins or mod rules.</returns>
    public static CsRuleBook? Load(IModlistContext modlist)
    {
        var files = modlist.FilesUnder(Folder).Select(f => f.Replace('\\', '/')).ToList();
        if (files.Count == 0)
        {
            return null;
        }
        var plugins = Registry(files.Where(f => Directly(f, Folder + "Plugins/")).Select(f => Read(modlist, f) is { } ini ? CsPlugin.Read(f, ini) : null).OfType<CsPlugin>());
        var active = new Activation(modlist, plugins).Active;
        var name = active.LastOrDefault(p => p.UseTagSet is not null)?.UseTagSet ?? "FIS1";
        return new CsRuleBook(modlist, active, CsTagSet.Build(name, active, Read(modlist, Folder + "Rules (Tag Configuration)/tags.ini")));
    }

    /// <summary>The tag Complex Sorter gives the item, and the file of the rule that decided it; null for none.</summary>
    public (string Tag, string File)? Tag(CsItem item)
    {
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
        foreach (var set in Plugins(new CsSectionKey(CsPriority.AfterMatch, false, item.RecordType)))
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
        if (item.RecordType == "ARMO" && (item.IsArmor ? "-armor" : "-clothes") is var variant && _tags.Has(ident + variant))
        {
            ident += variant;
        }
        return _tags.Resolve(ident) is { } tag ? (tag, file) : null;
    }

    // before-all plugins, plugins' rules for the item's mods, the mods' own rule files, before-main plugins, then main plugins
    private IEnumerable<CsRuleSet> Sets(CsItem item, bool prefilter)
    {
        var type = item.RecordType;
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

    private IEnumerable<CsRuleSet> ModRules(string mod, bool prefilter, string type)
    {
        var path = $"{Folder}Rules (Mods)/{mod}.ini";
        if (!_modRules.TryGetValue(mod, out var ini))
        {
            _modRules[mod] = ini = Read(_modlist, path);
        }
        if (ini is null)
        {
            yield break;
        }
        foreach (var wanted in new[] { type, "ALL" })
        {
            foreach (var (name, lines) in ini.Sections)
            {
                var parts = name.Split(':').ToList();
                if (CsNames.Typed(parts) is var (isPrefilter, sectionType) && isPrefilter == prefilter && sectionType == wanted)
                {
                    var skipped = 0;
                    yield return CsRuleSet.Read(path, lines, ref skipped);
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
