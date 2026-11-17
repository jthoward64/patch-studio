// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>A record's keywords, name and fields once Edits apply on top of the load order.</summary>
public sealed record EffectiveRecord(IReadOnlySet<KeywordRef> Keywords, string? Name, IReadOnlyDictionary<RecordField, double> Fields)
{
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="edits">Edits targeting the record, in order; later ones win.</param>
    public static EffectiveRecord Of(IRecordContext record, IEnumerable<Edit> edits)
    {
        var keywords = record.Keywords.Select(k => (KeywordRef)new KeywordForm(k)).ToHashSet();
        var name = record.Name;
        var prefixes = new List<string>();
        var suffixes = new List<string>();
        var fields = new Dictionary<RecordField, double>();
        foreach (var edit in edits.Where(e => e.Target == record.FormKey))
        {
            switch (edit)
            {
                case AddKeyword add:
                    keywords.Add(add.Keyword);
                    break;
                case RemoveKeyword remove:
                    keywords.Remove(remove.Keyword);
                    break;
                case SetName set:
                    name = set.Name;
                    break;
                case AddNameTag { Position: NameTagPosition.Prefix } tag:
                    prefixes.Add(tag.Text);
                    break;
                case AddNameTag tag:
                    suffixes.Add(tag.Text);
                    break;
                case SetField field:
                    fields[field.Field] = field.Value;
                    break;
                case DistributeItem or AddToFormList:
                    break;
                default:
                    throw new UnreachableException();
            }
        }
        return new EffectiveRecord(keywords, NameTags.Compose(name, prefixes, suffixes), fields);
    }
}
