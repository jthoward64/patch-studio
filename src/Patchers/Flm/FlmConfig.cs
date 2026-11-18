// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>The installed FLM configs parsed in FLM's passes (Manipulator.hpp:391-533), their forms not yet looked up.</summary>
internal sealed class FlmConfig
{
    private readonly ProblemLog _problems = new();

    private FlmConfig(IReadOnlyList<FlmEntry> entries, IReadOnlySet<string> collections) => (Entries, Collections) = (entries, collections);

    /// <summary>Aliases, groups and additions, in the order FLM parses them: file by file, each file's aliases and groups first.</summary>
    public IReadOnlyList<FlmEntry> Entries { get; }

    /// <summary>The names collections are declared under.</summary>
    public IReadOnlySet<string> Collections { get; }

    public IReadOnlyList<string> Problems => _problems.Lines;

    public static FlmConfig Read(IModlistContext modlist)
    {
        var files = FlmFiles.List(modlist)
            .Select(p => SimpleIni.Read(modlist, p).Select(e => (e.Source, Key: FlmText.Lower(e.Key), Value: FlmText.Sanitize(e.Value))).ToList())
            .ToList();
        var filters = new Dictionary<string, bool>(StringComparer.Ordinal);
        var collections = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            foreach (var (_, _, value) in file.Where(e => e.Key == "filter"))
            {
                Filter(value, filters, modlist);
            }
            foreach (var sections in file.Where(e => e.Key == "collection").Select(e => FlmText.Split(e.Value, '|')).Where(s => s.Length is 3 or 4))
            {
                collections.Add(sections[0]);
            }
        }
        List<FlmEntry> entries = [];
        var config = new FlmConfig(entries, collections);
        var parser = new FlmLineParser(modlist, filters, collections, config._problems);
        foreach (var file in files)
        {
            var named = file.Where(e => e.Key is "alias" or "group");
            var rest = file.Where(e => e.Key is not ("alias" or "group" or "collection" or "filter"));
            entries.AddRange(named.Concat(rest).Select(e => parser.Parse(e.Key, e.Value, e.Source)).OfType<FlmEntry>());
        }
        return config;
    }

    // a filter is decided once, as read; a later one of the same name, or an invalid one, is dropped (Manipulator.hpp:1143-1176)
    private static void Filter(string value, Dictionary<string, bool> filters, IModlistContext modlist)
    {
        var sections = FlmText.Split(FlmText.SanitizeFilter(value), '|');
        if (sections.Length != 2 || filters.ContainsKey(sections[0]))
        {
            return;
        }
        if (FlmFilter.Evaluate(sections[1], modlist) is var result and not FlmFilterResult.Invalid)
        {
            filters[sections[0]] = result == FlmFilterResult.Met;
        }
    }
}
