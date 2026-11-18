// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;

namespace PatchStudio.Contract.Edits;

/// <summary>A record's keywords, name and fields once Edits apply on top of the load order.</summary>
/// <param name="Keywords">Its keywords.</param>
/// <param name="Name">Its name, tags included.</param>
/// <param name="Fields">The fields Edits set, with their last values.</param>
/// <param name="BipedSlots">Its biped slots; null for a record without them.</param>
public sealed record EffectiveRecord(
    IReadOnlySet<KeywordRef> Keywords, string? Name, IReadOnlyDictionary<RecordField, double> Fields, IReadOnlySet<int>? BipedSlots = null)
{
    /// <summary>Applies the Edits that target the record, in order.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="edits">Edits targeting the record, in order; later ones win.</param>
    public static EffectiveRecord Of(IRecordContext record, IEnumerable<Edit> edits)
    {
        var keywords = record.Keywords.Select(k => (KeywordRef)new KeywordForm(k)).ToHashSet();
        var name = record.Name;
        var prefixes = new List<string>();
        var suffixes = new List<string>();
        var fields = new Dictionary<RecordField, double>();
        var slots = record.BipedSlots?.ToHashSet();
        double? Current(RecordField field) => fields.TryGetValue(field, out var set) ? set : record.Field(field);
        foreach (var edit in edits.Where(e => e.Target == record.FormKey))
        {
            switch (edit.Change)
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
                case AddToField add when Current(add.Field) is { } value:
                    fields[add.Field] = value + add.Amount;
                    break;
                case MultiplyField multiply when Current(multiply.Field) is { } value:
                    fields[multiply.Field] = value * multiply.Factor;
                    break;
                case AddToField or MultiplyField:
                    break;
                case AddBipedSlot add:
                    slots?.Add(add.Slot);
                    break;
                case RemoveBipedSlot remove:
                    slots?.Remove(remove.Slot);
                    break;
                case DistributeItem or AddToFormList or FrameworkAction:
                    break;
                default:
                    throw new UnreachableException();
            }
        }
        return new EffectiveRecord(keywords, NameTags.Compose(name, prefixes, suffixes), fields, slots);
    }
}
