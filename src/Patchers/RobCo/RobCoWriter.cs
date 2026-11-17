// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>Writes Edits as RobCo Patcher lines, one per record, filtered to it by form.</summary>
public sealed class RobCoWriter(IModlistContext modlist) : IWriter
{
    private const string Root = "F4SE/Plugins/RobCo_Patcher";
    private const string Settings = "F4SE/Plugins/RobCo_Patcher.ini";

    public WriterInfo Info { get; } = new("robco", "RobCo Patcher", "INI files RobCo Patcher applies at runtime, one folder per record type.");

    public bool CanExpress(Edit edit, IRecordContext target) => RobCoType.Of(target.RecordType) is { } type && edit switch
    {
        AddKeyword add => type.AddsKeywords && FormRefs.Resolve(modlist, add.Keyword) is not null,
        RemoveKeyword remove => type.RemovesKeywords && FormRefs.Resolve(modlist, remove.Keyword) is not null,
        SetName set => type.Names && Nameable(set.Name) && Nameable(target.Name),
        AddNameTag tag => type.Names && Nameable(tag.Text) && Nameable(target.Name),
        SetField field => type.Fields?.ContainsKey(field.Field) ?? false,
        DistributeItem => type.Distribution != RobCoDistribution.None,
        AddToFormList => type.FormList,
        _ => false,
    };

    public WriteResult Write(WriteRequest request)
    {
        var problems = new List<string>();
        var folders = new SortedDictionary<string, (string Switch, List<string> Lines)>(StringComparer.Ordinal);
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            if (!request.Records.TryGetValue(edits.Key, out var target) || RobCoType.Of(target.RecordType) is not { } type)
            {
                problems.Add($"{edits.Key}: not a record RobCo Patcher patches");
                continue;
            }
            if (!folders.TryGetValue(type.Folder, out var folder))
            {
                folders[type.Folder] = folder = (type.Switch, []);
            }
            folder.Lines.Add(Line(type, target, [.. edits]));
        }

        var settings = ReadSettings();
        var files = new List<string>();
        var name = SafeName(request.Name);
        foreach (var (folder, (@switch, lines)) in folders)
        {
            var path = $"{Root}/{folder}/{name}.ini";
            var full = Path.Combine(request.OutputDirectory, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllLines(full, ["// Written by PatchStudio", .. lines]);
            files.Add(path);
            if (settings?.Get("Patcher", @switch) is not "1")
            {
                problems.Add($"{folder}: {@switch} is not 1 in {Settings}, so RobCo Patcher skips this folder");
            }
        }
        return new WriteResult(files, problems);
    }

    // filter first, the name last: every other value runs to the next ':'
    private string Line(RobCoType type, IRecordContext target, IReadOnlyList<Edit> edits)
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
            RobCoDistribution.LeveledList => "addToLLs",
            RobCoDistribution.Container => "addToContainers",
            _ => "objectsToAdd",
        }, items.Select(i => type.Distribution switch
        {
            RobCoDistribution.LeveledList => $"{FormRefs.Pipe(i.Item)}~{i.Level}~{i.Count}~0",
            RobCoDistribution.Container => $"{FormRefs.Pipe(i.Item)}~{i.Count}",
            _ => $"{FormRefs.Pipe(i.Item)}={i.Count}",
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

    // fullName=~...~ cannot carry a tilde
    private static bool Nameable(string? name) => name is null || !name.Contains('~', StringComparison.Ordinal);

    // RobCo Patcher skips a file whose name holds a plugin extension unless that plugin is loaded
    private static string SafeName(string name) =>
        name.Replace(".esp", "_esp", StringComparison.OrdinalIgnoreCase)
            .Replace(".esm", "_esm", StringComparison.OrdinalIgnoreCase)
            .Replace(".esl", "_esl", StringComparison.OrdinalIgnoreCase);

    private IniValues? ReadSettings()
    {
        using var stream = modlist.OpenFile(Settings);
        if (stream is null)
        {
            return null;
        }
        using var reader = new StreamReader(stream);
        return IniValues.Read(reader);
    }
}
