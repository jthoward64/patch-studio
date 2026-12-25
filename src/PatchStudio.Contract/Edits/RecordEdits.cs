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
    Description,
    Text,
    Field,
    Link,
    Flag,
    BipedSlots,
    AttachParentSlots,
    ObjectModProperties,
    Entries,
    Effects,
    Ingredients,
    Conditions,
    NamingRuleEntries,
    FormListItems,
    Items,
    StatRanges,
}

/// <summary>
/// A record's keywords, name, fields and slots as changes leave them, changed in place one change at a time; each part is read from the record until
/// a change first touches it, then copied.
/// </summary>
internal sealed partial class RecordEdits(IRecordContext record)
{
    private static readonly Dictionary<RecordField, double> NoFields = [];
    private static readonly Dictionary<RecordLink, FormKey?> NoLinks = [];
    private static readonly Dictionary<RecordFlagKind, bool> NoFlags = [];
    private static readonly Dictionary<RecordList, HashSet<FormKey>> NoEntries = [];
    private static readonly Dictionary<(RecordText, int?), string> NoTexts = [];

    private List<string>? _prefixes;
    private List<string>? _suffixes;

    // fields changes left without a value
    private HashSet<RecordField>? _cleared;

    private HashSet<KeywordRef>? _keywords;

    // a record as the load order leaves it as keyword refs, made once when read
    private HashSet<KeywordRef>? _heldKeywords;
    private Dictionary<RecordField, double>? _fields;
    private Dictionary<RecordLink, FormKey?>? _links;
    private Dictionary<RecordFlagKind, bool>? _flags;
    private HashSet<int>? _bipedSlots;
    private HashSet<FormKey>? _attachParentSlots;
    private List<ObjectModProperty>? _objectModProperties;
    private List<AddNamingRuleEntry>? _namingRuleEntries;
    private Dictionary<RecordList, HashSet<FormKey>>? _entries;

    /// <summary>Whether a change has touched the keywords.</summary>
    public bool KeywordsChanged => _keywords is not null;

    /// <summary>Whether the keywords may hold one only made at runtime: a record as the load order leaves it holds none until a change adds one.</summary>
    public bool MayHoldRuntime => _keywords is not null || !ReferenceEquals(record.Base, record);

    public IReadOnlySet<KeywordRef> Keywords => _keywords ?? (ReferenceEquals(record.Base, record) ? _heldKeywords ??= Held(record) : record.KeywordRefs);

    /// <summary>The fields changes set, with their last values.</summary>
    public IReadOnlyDictionary<RecordField, double> Fields => _fields ?? NoFields;

    /// <summary>The links changes set, with their last forms.</summary>
    public IReadOnlyDictionary<RecordLink, FormKey?> Links => _links ?? NoLinks;

    /// <summary>The flags changes set, with their last states.</summary>
    public IReadOnlyDictionary<RecordFlagKind, bool> Flags => _flags ?? NoFlags;

    public IReadOnlySet<int>? BipedSlots => _bipedSlots ?? record.BipedSlots;

    public IReadOnlySet<FormKey>? AttachParentSlots => _attachParentSlots ?? record.AttachParentSlots;

    public IReadOnlyList<ObjectModProperty>? ObjectModProperties => _objectModProperties ?? record.ObjectModProperties;

    public IReadOnlyList<AddNamingRuleEntry> NamingRuleEntries => _namingRuleEntries ?? record.NamingRuleEntries;

    /// <summary>The stat ranges as changes leave them, copied from the record when first touched.</summary>
    public IReadOnlyDictionary<NpcStat, StatRange> StatRanges => _statRanges ?? record.StatRanges;

    private Dictionary<NpcStat, StatRange>? _statRanges;

    /// <summary>The effects as changes leave them, copied from the record when first touched; null for a record without them.</summary>
    public IReadOnlyList<RecordEffect>? Effects => _effects ?? record.Effects;

    private List<RecordEffect>? _effects;

    // the magic effects of the touched effects, null until read
    private HashSet<FormKey>? _effectForms;

    /// <summary>What a recipe takes as changes leave it, copied from the record when first touched; null for a record without it.</summary>
    public IReadOnlyList<RecordIngredient>? Ingredients => _ingredients ?? record.Ingredients;

    private List<RecordIngredient>? _ingredients;

    /// <summary>The conditions as changes leave them, copied from the record when first touched; null where the record's are not read.</summary>
    public IReadOnlyList<RecordCondition>? Conditions => _conditions ?? record.Conditions;

    private List<RecordCondition>? _conditions;

    /// <summary>A form list's forms as changes leave them, copied from the record when first touched; null for other records.</summary>
    public IReadOnlyList<FormKey>? FormListItems => _formList ?? record.FormListItems;

    private List<FormKey>? _formList;

    /// <summary>A list's entries as changes leave them, copied from the record when first touched; null for a record without them.</summary>
    public IReadOnlyList<RecordItem>? Items => _items ?? record.Items;

    private List<RecordItem>? _items;

    /// <summary>The lists changes touched, as they leave them.</summary>
    public IReadOnlyDictionary<RecordList, HashSet<FormKey>> Entries => _entries ?? NoEntries;

    public IReadOnlySet<FormKey>? EntriesOf(RecordList list) =>
        list == RecordList.Effects && _effects is { } effects ? _effectForms ??= [.. effects.Select(e => e.Effect).OfType<FormKey>()]
        : _entries is { } entries && entries.TryGetValue(list, out var touched) ? touched
        : record.Entries(list);

    // the list as changes leave it, copied from the record when first touched; null for a record without it
    private HashSet<FormKey>? Touched(RecordList list)
    {
        var entries = _entries ??= [];
        if (!entries.TryGetValue(list, out var touched) && record.Entries(list) is { } before)
        {
            entries[list] = touched = [.. before];
        }
        return touched;
    }

    private HashSet<KeywordRef> WrittenKeywords => _keywords ??= FromLoadOrder ? Copied(record.Keywords) : Copied(Keywords);

    // a record read from the load order whose keywords no change has touched or read as refs, which hold loaded keywords only
    private bool FromLoadOrder => _keywords is null && _heldKeywords is null && ReferenceEquals(record.Base, record);

    // whether the keywords hold one, without making the refs of a record read from the load order
    private bool HoldsKeyword(KeywordRef keyword) => FromLoadOrder ? keyword is KeywordForm form && record.Keywords.Contains(form.FormKey) : Keywords.Contains(keyword);

    private Dictionary<RecordField, double> WrittenFields => _fields ??= [];

    private Dictionary<RecordLink, FormKey?> WrittenLinks => _links ??= [];

    private Dictionary<RecordFlagKind, bool> WrittenFlags => _flags ??= [];

    private Dictionary<NpcStat, StatRange> WrittenStatRanges => _statRanges ??= record.StatRanges.ToDictionary();

    private HashSet<int>? WrittenBipedSlots => _bipedSlots ??= record.BipedSlots?.ToHashSet();

    private HashSet<FormKey>? WrittenAttachParentSlots => _attachParentSlots ??= record.AttachParentSlots?.ToHashSet();

    private List<ObjectModProperty>? WrittenObjectModProperties => _objectModProperties ??= record.ObjectModProperties?.ToList();

    private string? BaseName { get; set; } = record.Name;

    public string? Name => _prefixes is null && _suffixes is null ? BaseName : NameTags.Compose(BaseName, _prefixes ?? [], _suffixes ?? []);

    /// <summary>The description a change set; null when none did.</summary>
    public string? Description { get; private set; }

    /// <summary>The texts changes set, with their last values.</summary>
    public IReadOnlyDictionary<(RecordText Text, int? Index), string> Texts => _texts ?? NoTexts;

    private Dictionary<(RecordText Text, int? Index), string>? _texts;

    public double? Field(RecordField field) =>
        _fields is { } fields && fields.TryGetValue(field, out var value) ? value : _cleared?.Contains(field) == true ? null : record.Field(field);

    public FormKey? Link(RecordLink link) => _links is { } links && links.TryGetValue(link, out var value) ? value : record.Link(link);

    public bool? Flag(RecordFlagKind flag) =>
        flag == RecordFlagKind.PcLevelMult && Fields.ContainsKey(RecordField.LevelMult) ? true
        : flag == RecordFlagKind.PcLevelMult && Fields.ContainsKey(RecordField.Level) ? false
        : _flags is { } flags && flags.TryGetValue(flag, out var on) ? on : record.Flag(flag);

    // a record as the load order leaves it holds only loaded keywords, read without making its refs
    private static HashSet<KeywordRef> Held(IRecordContext record)
    {
        var refs = new HashSet<KeywordRef>(record.Keywords.Count);
        foreach (var keyword in record.Keywords)
        {
            refs.Add(new KeywordForm(keyword));
        }
        return refs;
    }

    // room for what a layer typically adds without growing
    private static HashSet<KeywordRef> Copied(IReadOnlySet<FormKey> loaded)
    {
        var copied = new HashSet<KeywordRef>(loaded.Count + 16);
        foreach (var keyword in loaded)
        {
            copied.Add(new KeywordForm(keyword));
        }
        return copied;
    }

    private static HashSet<KeywordRef> Copied(IReadOnlySet<KeywordRef> held)
    {
        var copied = new HashSet<KeywordRef>(held.Count + 16);
        copied.UnionWith(held);
        return copied;
    }

    public RecordPart Apply(Change change) => Remapped(change) switch
    {
        AddKeyword add => !HoldsKeyword(add.Keyword) && WrittenKeywords.Add(add.Keyword) ? RecordPart.Keywords : RecordPart.None,
        RemoveKeyword remove => HoldsKeyword(remove.Keyword) && WrittenKeywords.Remove(remove.Keyword) ? RecordPart.Keywords : RecordPart.None,
        SetName set => Rename(set.Name),
        SetDescription set => Describe(set.Text),
        SetText set => Put(_texts ??= [], (set.Text, set.Index), set.Value, RecordPart.Text),
        AddNameTag { Position: NameTagPosition.Prefix } tag => Tag(_prefixes ??= [], tag.Text),
        AddNameTag tag => Tag(_suffixes ??= [], tag.Text),
        SetField { Field: RecordField.Level or RecordField.LevelMult } set when Flag(RecordFlagKind.PcLevelMult) is not null => Level(set.Field, set.Value),
        SetField set => Put(WrittenFields, set.Field, set.Value, RecordPart.Field),
        AddToField add when Field(add.Field) is { } value && Sum(value, add) is { } sum => Put(WrittenFields, add.Field, sum, RecordPart.Field),
        MultiplyField multiply when Field(multiply.Field) is { } value && Product(value, multiply) is { } product => Put(WrittenFields, multiply.Field, product, RecordPart.Field),
        AddToField or MultiplyField => RecordPart.None,
        SetLink set => Put(WrittenLinks, set.Link, set.Value, RecordPart.Link),
        SetRecordFlag { Flag: RecordFlagKind.PcLevelMult } set when Flag(set.Flag) is not null => FollowPlayer(set.On),
        SetRecordFlag set => Put(WrittenFlags, set.Flag, set.On, RecordPart.Flag),
        AddBipedSlot add => BipedSlots?.Contains(add.Slot) == false && WrittenBipedSlots!.Add(add.Slot) ? RecordPart.BipedSlots : RecordPart.None,
        RemoveBipedSlot remove => BipedSlots?.Contains(remove.Slot) == true && WrittenBipedSlots!.Remove(remove.Slot) ? RecordPart.BipedSlots : RecordPart.None,
        AddAttachParentSlot add => AttachParentSlots?.Contains(add.Slot) == false && WrittenAttachParentSlots!.Add(add.Slot) ? RecordPart.AttachParentSlots : RecordPart.None,
        RemoveAttachParentSlot remove => AttachParentSlots?.Contains(remove.Slot) == true && WrittenAttachParentSlots!.Remove(remove.Slot)
            ? RecordPart.AttachParentSlots : RecordPart.None,
        AddObjectModProperty add when ObjectModProperties is not null => Append(WrittenObjectModProperties!, add.Property),
        AddObjectModProperty => RecordPart.None,
        RemoveObjectModProperty remove => ObjectModProperties?.Contains(remove.Property) == true && WrittenObjectModProperties!.Remove(remove.Property)
            ? RecordPart.ObjectModProperties : RecordPart.None,
        SwapObjectModPropertyForm swap => ObjectModProperties?.Any(swap.Swaps) == true && Swap(WrittenObjectModProperties!, swap) ? RecordPart.ObjectModProperties : RecordPart.None,
        DropObjectModProperties drop when ObjectModProperties is not null => Drop(drop),
        DropObjectModProperties => RecordPart.None,
        AddEntry add => Touched(add.List)?.Add(add.Form) == true ? RecordPart.Entries : RecordPart.None,
        RemoveEntry remove => Touched(remove.List)?.Remove(remove.Form) == true ? RecordPart.Entries : RecordPart.None,
        AddNamingRuleEntry add => AddNamingEntry(add),
        SetStatRange set => Put(WrittenStatRanges, set.Stat, set.Range, RecordPart.StatRanges),
        (AddEffect or RemoveEffect or ClearEffects or SetEffectValues or AddToEffectValues or ReplaceLinks or SetIngredient or RemoveIngredient or AddCondition or RemoveCondition
            or AddToFormList or RemoveFromFormList or DistributeItem or RemoveItem or ClearItems or FrameworkAction or HasTrait or NotTrait or RenameObjectTemplates or CarryField) and var listed
            => ChangeList(listed),
    };

    // the changes worked through a list of the record's, apart so that Apply makes no closure for the others
    private RecordPart ChangeList(Change change) => change switch
    {
        AddEffect add => ChangeEffects(e => e.Insert(add.First ? 0 : e.Count, new RecordEffect(add.Effect, add.Magnitude, add.Area, add.Duration, null))),
        RemoveEffect remove => ChangeEffects(e => e.RemoveAll(x => x.Effect == remove.Effect) > 0),
        ClearEffects => ChangeEffects(e =>
        {
            var any = e.Count > 0;
            e.Clear();
            return any;
        }),
        SetEffectValues set when set.Effect is null => ChangeEffects(e => e.Count > 0 && e[0].Effect is not null && Replace(e, 0, set.Apply(e[0]))),
        SetEffectValues set => ChangeEffects(e => ReplaceAll(e, x => x.Effect == set.Effect, set.Apply)),
        AddToEffectValues add => ChangeEffects(e => ReplaceAll(e, x => x.Effect == add.Effect, add.Apply)),
        ReplaceLinks replace => Replace(replace.From, replace.To),
        SetIngredient set => ChangeIngredients(i => SetCount(i, set.Item, set.Count)),
        RemoveIngredient remove => ChangeIngredients(i => i.RemoveAll(x => x.Item == remove.Item) > 0),
        AddCondition add => ChangeConditions(c =>
        {
            c.Insert(add.First ? 0 : c.Count, add.Condition.Unplaced());
            return true;
        }),
        RemoveCondition remove => ChangeConditions(c => c.RemoveAll(x => x.Unplaced() == remove.Condition.Unplaced()) > 0),
        AddToFormList add => ChangeFormList(l => Added(l, add.Item)),
        RemoveFromFormList remove => ChangeFormList(l => l.RemoveAll(f => f == remove.Item) > 0),
        DistributeItem item when !(item.Once && Holds(item.Item)) => ChangeItems(i => Added(i, Entry(item))),
        RemoveItem { First: true } remove => ChangeItems(i => i.FindIndex(e => remove.Takes(e.Item, e.Level, e.Count)) is var at and >= 0 && Taken(i, at)),
        RemoveItem remove => ChangeItems(i => i.RemoveAll(e => remove.Takes(e.Item, e.Level, e.Count)) > 0),
        ClearItems => ChangeItems(i => i.RemoveAll(_ => true) > 0),
        DistributeItem or FrameworkAction or HasTrait or NotTrait or RenameObjectTemplates or CarryField => RecordPart.None,
        _ => throw new System.Diagnostics.UnreachableException($"{change.GetType().Name} is applied by Apply"),
    };

    // an NPC keeps one number for a fixed level and thousandths of the player's; which of the two is set tells the flag
    private RecordPart Level(RecordField field, double value)
    {
        var other = field == RecordField.Level ? RecordField.LevelMult : RecordField.Level;
        WrittenFields[field] = value;
        WrittenFields.Remove(other);
        var cleared = _cleared ??= [];
        cleared.Remove(field);
        cleared.Add(other);
        _flags?.Remove(RecordFlagKind.PcLevelMult);
        return RecordPart.Field;
    }

    private RecordPart FollowPlayer(bool on) => (on, Field(RecordField.Level), Field(RecordField.LevelMult)) switch
    {
        (true, { } level, _) => Level(RecordField.LevelMult, NpcLevelNumber.AsMult((short)level)),
        (false, _, { } mult) => Level(RecordField.Level, NpcLevelNumber.AsLevel((float)mult)),
        _ => RecordPart.None,
    };

    private RecordPart ChangeFormList(Func<List<FormKey>, bool> change) =>
        (_formList ??= record.FormListItems?.ToList()) is { } items && change(items) ? RecordPart.FormListItems : RecordPart.None;

    private RecordPart ChangeItems(Func<List<RecordItem>, bool> change) =>
        (_items ??= record.Items?.ToList()) is { } items && change(items) ? RecordPart.Items : RecordPart.None;

    private static bool Added<T>(List<T> items, T item)
    {
        items.Add(item);
        return true;
    }

    private static bool Taken(List<RecordItem> items, int at)
    {
        items.RemoveAt(at);
        return true;
    }

    // a container's or NPC's counts summed in 32 bits, as the game counts what it holds; any entry of a list or outfit
    private bool Holds(FormKey item) =>
        Items is { } items && (record.RecordType is "Container" or "Npc"
            ? items.Where(e => e.Item == item).Aggregate(0, (sum, e) => unchecked(sum + e.Count!.Value)) != 0
            : items.Any(e => e.Item == item));

    // shaped as the list's entries are: a leveled list's with level and count, held unsigned as the game reads them, a container's or NPC's with a
    // count, an outfit's with neither
    private RecordItem Entry(DistributeItem item) => record.RecordType switch
    {
        "LeveledItem" or "LeveledNpc" or "LeveledSpell" => new RecordItem(item.Item, unchecked((ushort)item.Level), unchecked((ushort)item.Count)),
        "Outfit" => new RecordItem(item.Item, null, null),
        _ => new RecordItem(item.Item, null, item.Count),
    };

    private RecordPart ChangeIngredients(Func<List<RecordIngredient>, bool> change) =>
        (_ingredients ??= record.Ingredients?.ToList()) is { } ingredients && change(ingredients) ? RecordPart.Ingredients : RecordPart.None;

    private RecordPart ChangeConditions(Func<List<RecordCondition>, bool> change) =>
        (_conditions ??= record.Conditions?.ToList()) is { } conditions && change(conditions) ? RecordPart.Conditions : RecordPart.None;

    // the item's entries become one, where the first was, or last where there was none
    private static bool SetCount(List<RecordIngredient> ingredients, FormKey item, int count)
    {
        var wanted = new RecordIngredient(item, count);
        var at = ingredients.FindIndex(i => i.Item == item);
        if (at < 0)
        {
            ingredients.Add(wanted);
            return true;
        }
        var changed = ingredients[at] != wanted || ingredients.FindLastIndex(i => i.Item == item) != at;
        ingredients.RemoveAll(i => i.Item == item);
        ingredients.Insert(at, wanted);
        return changed;
    }

    // changes the effects in place, copying them from the record first; nothing for a record without them
    private RecordPart ChangeEffects(Action<List<RecordEffect>> change) => ChangeEffects(e =>
    {
        change(e);
        return true;
    });

    private RecordPart ChangeEffects(Func<List<RecordEffect>, bool> change)
    {
        if ((_effects ??= record.Effects?.ToList()) is not { } effects || !change(effects))
        {
            return RecordPart.None;
        }
        _effectForms = null;
        return RecordPart.Effects;
    }

    private static bool Replace(List<RecordEffect> effects, int at, RecordEffect effect)
    {
        var changed = effects[at] != effect;
        effects[at] = effect;
        return changed;
    }

    private static bool ReplaceAll(List<RecordEffect> effects, Func<RecordEffect, bool> matches, Func<RecordEffect, RecordEffect> change)
    {
        var any = false;
        for (var i = 0; i < effects.Count; i++)
        {
            if (matches(effects[i]))
            {
                any |= Replace(effects, i, change(effects[i]));
            }
        }
        return any;
    }

    // an object mod's keywords are its Keywords properties adding them
    private RecordPart Drop(DropObjectModProperties drop)
    {
        var dropped = ObjectModProperties!.Any(drop.Drops) && WrittenObjectModProperties!.RemoveAll(drop.Drops) > 0;
        var unkeyworded = Keywords.Any(drop.DropsKeyword) && WrittenKeywords.RemoveWhere(drop.DropsKeyword) > 0;
        return dropped ? RecordPart.ObjectModProperties : unkeyworded ? RecordPart.Keywords : RecordPart.None;
    }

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

    private RecordPart Describe(string text)
    {
        Description = text;
        return RecordPart.Description;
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

    // null when the framework would reject it
    private static double? Sum(double held, AddToField add) => add.Whole is { } whole ? whole.Of(held, 1, add.Amount) : held + add.Amount;

    private static double? Product(double held, MultiplyField multiply) => multiply.Whole is { } whole ? whole.Of(held, multiply.Factor, 0) : held * multiply.Factor;

    private static RecordPart Put<TKey, TValue>(Dictionary<TKey, TValue> values, TKey key, TValue value, RecordPart part)
        where TKey : notnull
    {
        values[key] = value;
        return part;
    }

    private RecordPart AddNamingEntry(AddNamingRuleEntry entry)
    {
        if (NamingRuleEntries.Contains(entry))
        {
            return RecordPart.None;
        }
        (_namingRuleEntries ??= [.. record.NamingRuleEntries]).Add(entry);
        return RecordPart.NamingRuleEntries;
    }

    private static RecordPart Append(List<ObjectModProperty> properties, ObjectModProperty property)
    {
        properties.Add(property);
        return RecordPart.ObjectModProperties;
    }
}
