// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace PatchStudio.Patchers.Scourge;

/// <summary>The filters of SCOURGE's YAML files as its installed DLL reads them (YamlParser.h LoadConfigs).</summary>
internal static class ScourgeFilters
{
    /// <summary>Every filter SCOURGE keeps, in the order it tries them.</summary>
    /// <param name="modlist">The data folder and load order.</param>
    /// <param name="problems">Gets what SCOURGE cannot read, drops or reads otherwise than written.</param>
    public static IReadOnlyList<ScourgeFilter> Read(IModlistContext modlist, ProblemLog problems)
    {
        List<ScourgeFilter> filters = [];
        foreach (var file in Files(modlist))
        {
            if (Root(modlist, file) is not { } root)
            {
                problems.Add(UnreadReason.Skipped(Strings.ProblemFile), file);
                continue;
            }
            foreach (var (key, node) in root.Children)
            {
                var source = new RuleSource(file, Line(key));
                if (node is not YamlMappingNode filter || Filter(filter, source, modlist, problems) is not { } read)
                {
                    problems.Add(UnreadReason.Skipped(Strings.ProblemFilter), source.ToString());
                    continue;
                }
                if (!read.Kept)
                {
                    problems.Add(UnreadReason.Skipped(Strings.ProblemDropped), source.ToString());
                    continue;
                }
                filters.Add(read);
            }
        }
        return filters;
    }

    // the folder's own files ending in .yaml in any case, in the order a directory listing gives them
    public static IEnumerable<string> Files(IModlistContext modlist) =>
        FolderWalk.BreadthFirst(modlist, ScourgeFramework.Folder)
            .Where(p => p.Count(c => c == '/') == 1 && Path.GetExtension(p).Equals(".yaml", StringComparison.OrdinalIgnoreCase));

    private static YamlMappingNode? Root(IModlistContext modlist, string file)
    {
        using var stream = modlist.OpenFile(file);
        if (stream is null)
        {
            return null;
        }
        using var reader = new StreamReader(stream);
        var yaml = new YamlStream();
        try
        {
            yaml.Load(new RepeatedKeys(new Parser(reader)));
        }
        catch (YamlException)
        {
            return null;
        }
        return yaml.Documents is [{ RootNode: YamlMappingNode root }, ..] ? root : null;
    }

    private static ScourgeFilter? Filter(YamlMappingNode node, RuleSource source, IModlistContext modlist, ProblemLog problems)
    {
        var globals = Child(Child(node, "GlobalVariables"), "String") switch
        {
            null => "",
            YamlScalarNode written => written.Value ?? "",
            _ => null,
        };
        if (globals is null || Child(node, "GlobalVariables") is not (null or YamlMappingNode))
        {
            return null;
        }
        if (Forms(node, "Forms", source, modlist, problems, null) is not { } forms
            || Forms(node, "Races", source, modlist, problems, "Race") is not { } races
            || Forms(node, "Factions", source, modlist, problems, "Faction") is not { } factions
            || Forms(node, "Keywords", source, modlist, problems, "Keyword") is not { } keywords
            || Mults(Child(node, "ActorValues"), source, problems) is not { } mults)
        {
            return null;
        }
        var (male, female) = Child(node, "Gender") switch
        {
            null => (true, true),
            YamlMappingNode gender => (Sex(gender, "Male", source, problems), Sex(gender, "Female", source, problems)),
            _ => (false, false),
        };
        if (Child(node, "Gender") is not (null or YamlMappingNode))
        {
            return null;
        }
        if (male is null || female is null)
        {
            problems.Add(UnreadReason.Unsupported(Strings.ProblemGenderUndefined), source.ToString());
        }
        return new ScourgeFilter(globals, source, forms, races, factions, keywords, male, female, mults);
    }

    // an NPC by FormID and plugin only; a race, faction or keyword by editor ID first (LoadConfigs in the shipped DLL, not its repository)
    private static List<FormKey>? Forms(YamlMappingNode node, string key, RuleSource source, IModlistContext modlist, ProblemLog problems, string? byEditorId)
    {
        var listed = Child(node, key);
        if (listed is null or YamlScalarNode { Value: null or "" or "~" or "null" })
        {
            return [];
        }
        if (listed is not YamlSequenceNode entries)
        {
            return null;
        }
        List<FormKey> found = [];
        foreach (var entry in entries.Children)
        {
            var at = new RuleSource(source.Path, Line(entry)).ToString();
            if (entry is not YamlMappingNode fields)
            {
                return null;
            }
            var (editorId, formId, plugin) = (Scalar(Child(fields, "EditorID")), Scalar(Child(fields, "FormID")), Scalar(Child(fields, "Plugin")));
            if (byEditorId is not null && editorId is { Length: > 0 } && GameEditorIds.For(modlist).Find(editorId) is { } named && modlist.IsRecordType(named, byEditorId) == true)
            {
                found.Add(named);
                continue;
            }
            if (string.Equals(formId, "null", StringComparison.OrdinalIgnoreCase) || string.Equals(plugin, "null", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (Id(formId) is not { } id)
            {
                problems.Add(UnreadReason.Skipped(Strings.ProblemFormId), at);
                continue;
            }
            if (plugin is null || FormRefs.Local(plugin, id, modlist) is not { } form || (byEditorId is not null ? modlist.IsRecordType(form, byEditorId) : modlist.IsRecordType(form, "Npc")) != true)
            {
                problems.Add(UnreadReason.Skipped(Strings.ProblemNotFound), at);
                continue;
            }
            found.Add(form);
        }
        return found;
    }

    // TruncateFormID: an 0x prefix dropped, then past six characters only the last six of what was written; then std::stoul in base 16
    private static uint? Id(string? written)
    {
        if (written is null)
        {
            return null;
        }
        var text = written.Length > 6 ? written[^6..] : written.StartsWith("0x", StringComparison.Ordinal) ? written[2..] : written;
        return CNumbers.Stoul(text, 16).Value is { } id ? (uint)id : null;
    }

    private static Dictionary<NpcStat, double>? Mults(YamlNode? node, RuleSource source, ProblemLog problems)
    {
        var mults = ScourgeStats.All.ToDictionary(s => s, _ => 1.0);
        if (node is null)
        {
            return mults;
        }
        if (node is not YamlMappingNode values)
        {
            return null;
        }
        foreach (var (key, value) in values.Children)
        {
            if (ScourgeStats.Named(Scalar(key) ?? "") is not { } stat)
            {
                problems.Add(UnreadReason.Skipped(Strings.ProblemStat), new RuleSource(source.Path, Line(key)).ToString());
                continue;
            }
            if (Child(value, "Mult") is not { } mult)
            {
                continue;
            }
            if (!double.TryParse(Scalar(mult), NumberStyles.Float, CultureInfo.InvariantCulture, out var factor))
            {
                return null;
            }
            mults[stat] = factor;
        }
        return mults;
    }

    // GetGender: true, t or 1 and false, f or 0 in any case; anything else is false
    private static bool? Sex(YamlMappingNode gender, string key, RuleSource source, ProblemLog problems)
    {
        if (Child(gender, key) is not { } node)
        {
            return null;
        }
        var written = Scalar(node);
        if (Is(written, "true", "t", "1"))
        {
            return true;
        }
        if (!Is(written, "false", "f", "0"))
        {
            problems.Add(UnreadReason.Skipped(Strings.ProblemGender), new RuleSource(source.Path, Line(node)).ToString());
        }
        return false;
    }

    private static bool Is(string? written, params string[] words) => words.Any(w => string.Equals(written, w, StringComparison.OrdinalIgnoreCase));

    private static YamlNode? Child(YamlNode? node, string key) =>
        node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var child) ? child : null;

    private static string? Scalar(YamlNode? node) => node is YamlScalarNode scalar ? scalar.Value : null;

    private static int Line(YamlNode node) => (int)node.Start.Line;
}
