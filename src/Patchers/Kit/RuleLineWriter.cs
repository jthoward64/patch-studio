// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Writes Edits as one rule line per record, filtered to it by form, in its type's folder.</summary>
public sealed class RuleLineWriter(WriterInfo info, RuleFormat format, IModlistContext modlist) : IWriter
{
    private static readonly string[] PluginExtensions = [".esp", ".esm", ".esl"];

    public WriterInfo Info => info;

    public bool CanExpress(Edit edit, IRecordContext target) => format.Types.GetValueOrDefault(target.RecordType) is { } type && edit switch
    {
        AddKeyword add => type.AddsKeywords && FormRefs.Resolve(modlist, add.Keyword) is not null,
        RemoveKeyword remove => type.RemovesKeywords && FormRefs.Resolve(modlist, remove.Keyword) is not null,
        SetName set => type.Names && format.Nameable(set.Name) && (target.Name is null || format.Nameable(target.Name)),
        AddNameTag tag => type.Names && format.Nameable(tag.Text) && (target.Name is null || format.Nameable(target.Name)),
        SetField field => type.Fields?.ContainsKey(field.Field) ?? false,
        DistributeItem => type.Distribution != RuleDistribution.None,
        AddToFormList => type.FormList,
        _ => false,
    };

    public WriteResult Write(WriteRequest request)
    {
        var problems = new List<string>();
        var folders = new SortedDictionary<string, (string Switch, List<string> Lines)>(StringComparer.Ordinal);
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            if (!request.Records.TryGetValue(edits.Key, out var target) || format.Types.GetValueOrDefault(target.RecordType) is not { } type)
            {
                problems.Add($"{edits.Key}: not a record {info.DisplayName} patches");
                continue;
            }
            if (!folders.TryGetValue(type.Folder, out var folder))
            {
                folders[type.Folder] = folder = (type.Switch, []);
            }
            folder.Lines.Add(Line(type, target, [.. edits]));
        }

        var settings = IniValues.Open(modlist, format.Settings);
        var files = new List<string>();
        var name = SafeName(request.Name);
        foreach (var (folder, (@switch, lines)) in folders)
        {
            var path = $"{format.Root}/{folder}/{name}.ini";
            var full = Path.Combine(request.OutputDirectory, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllLines(full, [$"{format.Comment} Written by PatchStudio", .. lines]);
            files.Add(path);
            if (!RuleFormat.Enabled(settings, @switch))
            {
                problems.Add($"{folder}: {@switch} is not on in {format.Settings}, so {info.DisplayName} skips this folder");
            }
        }
        return new WriteResult(files, problems);
    }

    // filter first, the name last: every other value runs to the next ':'
    private string Line(RuleType type, IRecordContext target, IReadOnlyList<Edit> edits)
    {
        var effective = EffectiveRecord.Of(target, edits);
        var keywords = effective.Keywords.Select(k => FormRefs.Resolve(modlist, k)).OfType<FormKey>().ToHashSet();
        var parts = new List<string> { $"{type.Filter}={FormRefs.Pipe(target.FormKey)}" };
        AddList(parts, "keywordsToAdd", keywords.Where(k => !target.Keywords.Contains(k)).Select(FormRefs.Pipe));
        AddList(parts, "keywordsToRemove", target.Keywords.Where(k => !keywords.Contains(k)).Select(FormRefs.Pipe));
        foreach (var (field, value) in effective.Fields)
        {
            parts.Add($"{type.Fields![field]}={value.ToString(CultureInfo.InvariantCulture)}");
        }
        var items = edits.OfType<DistributeItem>().ToList();
        AddList(parts, type.Distribution switch
        {
            RuleDistribution.LeveledList => "addToLLs",
            RuleDistribution.Container => "addToContainers",
            RuleDistribution.Npc => "objectsToAdd",
            _ => "formsToAdd",
        }, items.Select(i => type.Distribution switch
        {
            RuleDistribution.LeveledList => format.LeveledListEntry(i),
            RuleDistribution.Container => $"{FormRefs.Pipe(i.Item)}~{i.Count}",
            RuleDistribution.Npc => $"{FormRefs.Pipe(i.Item)}={i.Count}",
            _ => FormRefs.Pipe(i.Item),
        }));
        AddList(parts, "formsToAdd", edits.OfType<AddToFormList>().Select(a => FormRefs.Pipe(a.Item)));
        if (edits.Any(e => e is SetName or AddNameTag) && effective.Name is { } name)
        {
            parts.Add($"fullName=~{name}~");
        }
        return string.Join(':', parts);
    }

    private static void AddList(List<string> parts, string key, IEnumerable<string> values)
    {
        var list = values.ToList();
        if (list.Count > 0)
        {
            parts.Add($"{key}={string.Join(',', list)}");
        }
    }

    // both patchers skip a file whose name holds a plugin extension unless that plugin is loaded
    private static string SafeName(string name) =>
        PluginExtensions.Aggregate(name, (n, e) => n.Replace(e, "_" + e[1..], StringComparison.OrdinalIgnoreCase));
}
