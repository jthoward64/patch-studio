// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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

    // fields changes left without a value
    private readonly HashSet<RecordField> _cleared = [];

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

    public double? Field(RecordField field) => Fields.TryGetValue(field, out var value) ? value : _cleared.Contains(field) ? null : record.Field(field);

    public FormKey? Link(RecordLink link) => Links.TryGetValue(link, out var value) ? value : record.Link(link);

    public bool? Flag(RecordFlagKind flag) =>
        flag == RecordFlagKind.PcLevelMult && Fields.ContainsKey(RecordField.LevelMult) ? true
        : flag == RecordFlagKind.PcLevelMult && Fields.ContainsKey(RecordField.Level) ? false
        : Flags.TryGetValue(flag, out var on) ? on : record.Flag(flag);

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

    public RecordPart Apply(Change change) => change switch
    {
        AddKeyword add => Keywords.Add(add.Keyword) ? RecordPart.Keywords : RecordPart.None,
        RemoveKeyword remove => Keywords.Remove(remove.Keyword) ? RecordPart.Keywords : RecordPart.None,
        SetName set => Rename(set.Name),
        AddNameTag { Position: NameTagPosition.Prefix } tag => Tag(_prefixes, tag.Text),
        AddNameTag tag => Tag(_suffixes, tag.Text),
        SetField { Field: RecordField.Level or RecordField.LevelMult } set when Flag(RecordFlagKind.PcLevelMult) is not null => Level(set.Field, set.Value),
        SetField set => Put(Fields, set.Field, set.Value, RecordPart.Field),
        AddToField add when Field(add.Field) is { } value => Put(Fields, add.Field, value + add.Amount, RecordPart.Field),
        MultiplyField multiply when Field(multiply.Field) is { } value => Put(Fields, multiply.Field, value * multiply.Factor, RecordPart.Field),
        AddToField or MultiplyField => RecordPart.None,
        SetLink set => Put(Links, set.Link, set.Value, RecordPart.Link),
        SetRecordFlag { Flag: RecordFlagKind.PcLevelMult } set when Flag(set.Flag) is not null => FollowPlayer(set.On),
        SetRecordFlag set => Put(Flags, set.Flag, set.On, RecordPart.Flag),
        AddBipedSlot add => BipedSlots?.Add(add.Slot) == true ? RecordPart.BipedSlots : RecordPart.None,
        RemoveBipedSlot remove => BipedSlots?.Remove(remove.Slot) == true ? RecordPart.BipedSlots : RecordPart.None,
        AddAttachParentSlot add => AttachParentSlots?.Add(add.Slot) == true ? RecordPart.AttachParentSlots : RecordPart.None,
        RemoveAttachParentSlot remove => AttachParentSlots?.Remove(remove.Slot) == true ? RecordPart.AttachParentSlots : RecordPart.None,
        AddObjectModProperty add when ObjectModProperties is { } properties => Append(properties, add.Property),
        AddObjectModProperty => RecordPart.None,
        RemoveObjectModProperty remove => ObjectModProperties?.Remove(remove.Property) == true ? RecordPart.ObjectModProperties : RecordPart.None,
        SwapObjectModPropertyForm swap => ObjectModProperties is { } swapped && Swap(swapped, swap) ? RecordPart.ObjectModProperties : RecordPart.None,
        AddEntry add => Touched(add.List)?.Add(add.Form) == true ? RecordPart.Entries : RecordPart.None,
        RemoveEntry remove => Touched(remove.List)?.Remove(remove.Form) == true ? RecordPart.Entries : RecordPart.None,
        DistributeItem or AddToFormList or FrameworkAction or HasTrait or NotTrait or SuppressSuggestion => RecordPart.None,
    };

    // an NPC keeps one number for a fixed level and thousandths of the player's; which of the two is set tells the flag
    private RecordPart Level(RecordField field, double value)
    {
        var other = field == RecordField.Level ? RecordField.LevelMult : RecordField.Level;
        Fields[field] = value;
        Fields.Remove(other);
        _cleared.Remove(field);
        _cleared.Add(other);
        Flags.Remove(RecordFlagKind.PcLevelMult);
        return RecordPart.Field;
    }

    private RecordPart FollowPlayer(bool on) => (on, Field(RecordField.Level), Field(RecordField.LevelMult)) switch
    {
        (true, { } level, _) => Level(RecordField.LevelMult, NpcLevelNumber.AsMult((short)level)),
        (false, _, { } mult) => Level(RecordField.Level, NpcLevelNumber.AsLevel((float)mult)),
        _ => RecordPart.None,
    };

    private static bool Swap(List<ObjectModProperty> properties, SwapObjectModPropertyForm swap)
    {
        var any = false;
        for (var i = 0; i < properties.Count; i++)
        {
            if (swap.Swaps(properties[i]))
            {
                properties[i] = properties[i] with { Form = swap.To };
                any = true;
            }
        }
        return any;
    }

    private RecordPart Rename(string? name)
    {
        BaseName = name;
        return RecordPart.Name;
    }

    private static RecordPart Tag(List<string> tags, string text)
    {
        tags.Add(text);
        return RecordPart.Name;
    }

    private static RecordPart Put<TKey, TValue>(Dictionary<TKey, TValue> values, TKey key, TValue value, RecordPart part)
        where TKey : notnull
    {
        values[key] = value;
        return part;
    }

    private static RecordPart Append(List<ObjectModProperty> properties, ObjectModProperty property)
    {
        properties.Add(property);
        return RecordPart.ObjectModProperties;
    }
}
