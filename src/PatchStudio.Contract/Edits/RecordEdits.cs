// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Edits;

/// <summary>Which part of a record a change touched.</summary>
internal enum RecordPart
{
    None,
    Keywords,
    Name,
    Field,
    Link,
    Flag,
    BipedSlots,
    AttachParentSlots,
    ObjectModProperties,
    Entries,
}

/// <summary>A record's keywords, name, fields and slots as changes leave them, changed in place one change at a time.</summary>
internal sealed class RecordEdits(IRecordContext record)
{
    private readonly List<string> _prefixes = [];
    private readonly List<string> _suffixes = [];

    public HashSet<KeywordRef> Keywords { get; } = Of(record.Keywords);

    /// <summary>The fields changes set, with their last values.</summary>
    public Dictionary<RecordField, double> Fields { get; } = [];

    /// <summary>The links changes set, with their last forms.</summary>
    public Dictionary<RecordLink, FormKey?> Links { get; } = [];

    /// <summary>The flags changes set, with their last states.</summary>
    public Dictionary<RecordFlagKind, bool> Flags { get; } = [];

    public HashSet<int>? BipedSlots { get; } = record.BipedSlots?.ToHashSet();

    public HashSet<FormKey>? AttachParentSlots { get; } = record.AttachParentSlots?.ToHashSet();

    public List<ObjectModProperty>? ObjectModProperties { get; } = record.ObjectModProperties?.ToList();

    /// <summary>The lists changes touched, as they leave them.</summary>
    public Dictionary<RecordList, HashSet<FormKey>> Entries { get; } = [];

    public IReadOnlySet<FormKey>? EntriesOf(RecordList list) => Entries.TryGetValue(list, out var entries) ? entries : record.Entries(list);

    // the list as changes leave it, copied from the record when first touched; null for a record without it
    private HashSet<FormKey>? Touched(RecordList list)
    {
        if (!Entries.TryGetValue(list, out var entries) && record.Entries(list) is { } before)
        {
            Entries[list] = entries = [.. before];
        }
        return entries;
    }

    private string? BaseName { get; set; } = record.Name;

    public string? Name => NameTags.Compose(BaseName, _prefixes, _suffixes);

    public double? Field(RecordField field) => Fields.TryGetValue(field, out var value) ? value : record.Field(field);

    public FormKey? Link(RecordLink link) => Links.TryGetValue(link, out var value) ? value : record.Link(link);

    public bool? Flag(RecordFlagKind flag) => Flags.TryGetValue(flag, out var on) ? on : record.Flag(flag);

    // room for what a layer typically adds without growing
    private static HashSet<KeywordRef> Of(IReadOnlySet<FormKey> keywords)
    {
        var refs = new HashSet<KeywordRef>(keywords.Count + 16);
        foreach (var keyword in keywords)
        {
            refs.Add(new KeywordForm(keyword));
        }
        return refs;
    }

    public RecordPart Apply(Change change)
    {
        switch (change)
        {
            case AddKeyword add:
                return Keywords.Add(add.Keyword) ? RecordPart.Keywords : RecordPart.None;
            case RemoveKeyword remove:
                return Keywords.Remove(remove.Keyword) ? RecordPart.Keywords : RecordPart.None;
            case SetName set:
                BaseName = set.Name;
                return RecordPart.Name;
            case AddNameTag { Position: NameTagPosition.Prefix } tag:
                _prefixes.Add(tag.Text);
                return RecordPart.Name;
            case AddNameTag tag:
                _suffixes.Add(tag.Text);
                return RecordPart.Name;
            case SetField set:
                Fields[set.Field] = set.Value;
                return RecordPart.Field;
            case AddToField add when Field(add.Field) is { } value:
                Fields[add.Field] = value + add.Amount;
                return RecordPart.Field;
            case MultiplyField multiply when Field(multiply.Field) is { } value:
                Fields[multiply.Field] = value * multiply.Factor;
                return RecordPart.Field;
            case AddToField or MultiplyField:
                return RecordPart.None;
            case SetLink set:
                Links[set.Link] = set.Value;
                return RecordPart.Link;
            case SetRecordFlag set:
                Flags[set.Flag] = set.On;
                return RecordPart.Flag;
            case AddBipedSlot add:
                return BipedSlots?.Add(add.Slot) == true ? RecordPart.BipedSlots : RecordPart.None;
            case RemoveBipedSlot remove:
                return BipedSlots?.Remove(remove.Slot) == true ? RecordPart.BipedSlots : RecordPart.None;
            case AddAttachParentSlot add:
                return AttachParentSlots?.Add(add.Slot) == true ? RecordPart.AttachParentSlots : RecordPart.None;
            case RemoveAttachParentSlot remove:
                return AttachParentSlots?.Remove(remove.Slot) == true ? RecordPart.AttachParentSlots : RecordPart.None;
            case AddObjectModProperty add when ObjectModProperties is { } properties:
                properties.Add(add.Property);
                return RecordPart.ObjectModProperties;
            case RemoveObjectModProperty remove:
                return ObjectModProperties?.Remove(remove.Property) == true ? RecordPart.ObjectModProperties : RecordPart.None;
            case AddObjectModProperty:
                return RecordPart.None;
            case AddEntry add:
                return Touched(add.List)?.Add(add.Form) == true ? RecordPart.Entries : RecordPart.None;
            case RemoveEntry remove:
                return Touched(remove.List)?.Remove(remove.Form) == true ? RecordPart.Entries : RecordPart.None;
            case DistributeItem or AddToFormList or FrameworkAction or HasTrait or NotTrait or SuppressSuggestion:
                return RecordPart.None;
            default:
                throw new UnreachableException();
        }
    }

    public EffectiveRecord ToRecord() =>
        new(Keywords.ToHashSet(), Name, new Dictionary<RecordField, double>(Fields), BipedSlots?.ToHashSet()) { Links = new Dictionary<RecordLink, FormKey?>(Links), Flags = new Dictionary<RecordFlagKind, bool>(Flags), AttachParentSlots = AttachParentSlots?.ToHashSet(), ObjectModProperties = ObjectModProperties?.ToList(), Entries = Entries.ToDictionary(e => e.Key, IReadOnlySet<FormKey> (e) => e.Value.ToHashSet()) };
}
