// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>What SkyPatcher's installed item lines do to a record: keywords, name and fields.</summary>
internal sealed class SkyPatcherRuntimeLayer(SkyPatcherConfig config, RuleFormat format) : IRuntimeLayer
{
    public RuntimeLayerInfo Info { get; } = new("SkyPatcher", new HashSet<Type> { typeof(AddKeyword), typeof(RemoveKeyword), typeof(SetName), typeof(SetField) }, "Changes SkyPatcher makes from the item INI files installed");

    public IReadOnlyList<string> Problems => config.Problems;

    // each line applies before the next, so a keyword one line adds counts for the lines after it
    public IEnumerable<Edit> Expand(IRecordContext record)
    {
        if (format.Types.GetValueOrDefault(record.RecordType) is not { } type || !SkyPatcherFilters.IsItemFolder(type.Folder))
        {
            return [];
        }
        var keywords = record.Keywords.ToHashSet();
        string? name = null;
        var fields = new Dictionary<RecordField, double>();
        foreach (var line in config.Lines(type.Folder).Where(l => l.Matches(record, keywords.Contains)))
        {
            keywords.UnionWith(line.Add);
            keywords.ExceptWith(line.Remove);
            name = line.Name ?? name;
            foreach (var (field, value) in line.Fields)
            {
                fields[field] = value;
            }
        }
        return
        [
            .. keywords.Where(k => !record.Keywords.Contains(k)).Select(k => new AddKeyword(record.FormKey, new KeywordForm(k))),
            .. record.Keywords.Where(k => !keywords.Contains(k)).Select(k => new RemoveKeyword(record.FormKey, new KeywordForm(k))),
            .. name is not null && name != record.Name ? [new SetName(record.FormKey, name)] : Array.Empty<Edit>(),
            .. fields.Select(f => new SetField(record.FormKey, f.Key, f.Value)),
        ];
    }
}
