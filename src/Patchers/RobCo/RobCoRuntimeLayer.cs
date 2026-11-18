// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.RobCo;

/// <summary>What RobCo Patcher's installed item lines do to a record: keywords, name and fields.</summary>
public sealed class RobCoRuntimeLayer : IRuntimeLayer
{
    private readonly RobCoConfig _config;

    internal RobCoRuntimeLayer(RobCoConfig config) => _config = config;

    public RuntimeLayerInfo Info { get; } = new("RobCo Patcher", new HashSet<Type> { typeof(AddKeyword), typeof(RemoveKeyword), typeof(SetName), typeof(SetField) }, "Changes RobCo Patcher makes from the item INI files installed");

    public IReadOnlyList<string> Problems => _config.Problems;

    // each line applies at once, so a keyword one line adds counts for the lines after it
    public IEnumerable<Edit> Expand(IRecordContext record)
    {
        if (RobCoFormat.Of(record.RecordType) is not { } type || !RobCoFormat.Evaluated(type))
        {
            return [];
        }
        var keywords = record.Keywords.ToHashSet();
        string? name = null;
        var fields = new Dictionary<RecordField, double>();
        foreach (var line in _config.Lines(type.Folder).Where(l => l.Matches(record.FormKey, keywords.Contains)))
        {
            keywords.UnionWith(line.Add);
            keywords.ExceptWith(line.Remove);
            name = line.Name ?? name;
            foreach (var (field, value) in line.Fields)
            {
                fields[field] = value;
            }
        }
        var edits = new List<Edit>();
        edits.AddRange(keywords.Where(k => !record.Keywords.Contains(k)).Select(k => new AddKeyword(record.FormKey, new KeywordForm(k))));
        edits.AddRange(record.Keywords.Where(k => !keywords.Contains(k)).Select(k => new RemoveKeyword(record.FormKey, new KeywordForm(k))));
        if (name is not null && name != record.Name)
        {
            edits.Add(new SetName(record.FormKey, name));
        }
        edits.AddRange(fields.Select(f => new SetField(record.FormKey, f.Key, f.Value)));
        return edits;
    }
}
