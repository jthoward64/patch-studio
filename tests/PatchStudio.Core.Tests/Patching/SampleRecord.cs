// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>A record as the load order leaves it with every part drawn at random from small pools, so changes often meet what it holds.</summary>
internal sealed class SampleRecord : IRecordContext
{
    private static readonly string[] Types = ["Armor", "Npc", "Container", "LeveledItem", "Outfit", "Weapon", "FormList", "ObjectModification"];

    private readonly Dictionary<RecordField, double> _fields = [];
    private readonly Dictionary<RecordLink, FormKey?> _links = [];
    private readonly Dictionary<RecordFlagKind, bool> _flags = [];
    private readonly Dictionary<RecordList, IReadOnlySet<FormKey>> _entries = [];
    private readonly Dictionary<RecordTrait, string> _traits = [];
    private readonly Func<string, FormKey?> _findKeyword;

    public SampleRecord(Lcg random, SamplePools pools, IMajorRecordGetter record, Func<string, FormKey?> findKeyword)
    {
        (Record, _findKeyword) = (record, findKeyword);
        RecordType = Types[random.Next(Types.Length)];
        Name = random.Next(4) == 0 ? null : "Iron Helmet";
        Keywords = Some(random, pools.Keywords);
        BipedSlots = random.Next(3) == 0 ? null : Some(random, [.. Enumerable.Range(30, 8)]);
        foreach (var field in Enum.GetValues<RecordField>().Where(_ => random.Next(3) == 0))
        {
            _fields[field] = random.Next(50);
        }
        foreach (var link in Enum.GetValues<RecordLink>().Where(_ => random.Next(3) == 0))
        {
            _links[link] = random.Next(4) == 0 ? null : pools.Form(random);
        }
        foreach (var flag in Enum.GetValues<RecordFlagKind>().Where(_ => random.Next(3) == 0))
        {
            _flags[flag] = random.Next(2) == 0;
        }
        foreach (var list in Enum.GetValues<RecordList>().Where(_ => random.Next(2) == 0))
        {
            _entries[list] = Some(random, pools.Forms);
        }
        foreach (var trait in Enum.GetValues<RecordTrait>().Where(_ => random.Next(2) == 0))
        {
            _traits[trait] = $"{trait} {random.Next(3)}";
        }
        AttachParentSlots = random.Next(3) == 0 ? null : Some(random, pools.Forms);
        ObjectModProperties = random.Next(3) == 0 ? null : [.. Enumerable.Range(0, random.Next(4)).Select(_ => pools.Property(random))];
        Conditions = random.Next(3) == 0 ? null : [.. Enumerable.Range(0, random.Next(4)).Select(i => pools.Condition(random) with { Source = i })];
        Ingredients = random.Next(3) == 0 ? null : [.. Enumerable.Range(0, random.Next(4)).Select(_ => new RecordIngredient(pools.Form(random), random.Next(5)))];
        NamingRuleSets = random.Next(3) == 0 ? null : [.. Enumerable.Range(0, random.Next(3)).Select(s => (IReadOnlyList<NamingRuleName>)[new NamingRuleName($"set {s}", [])])];
        FormListItems = random.Next(3) == 0 ? null : [.. Enumerable.Range(0, random.Next(4)).Select(_ => pools.Form(random))];
        Items = random.Next(3) == 0 ? null : [.. Enumerable.Range(0, random.Next(4)).Select(_ => new RecordItem(pools.Form(random), random.Next(3), random.Next(3)))];
        Effects = random.Next(3) == 0 ? null : [.. Enumerable.Range(0, random.Next(4)).Select(i => new RecordEffect(pools.Form(random), random.Next(9), random.Next(3), random.Next(3), i))];
        EffectKeywords = random.Next(3) == 0 ? null : Some(random, pools.Keywords);
    }

    public FormKey FormKey => Record.FormKey;

    public ModKey Plugin => Record.FormKey.ModKey;

    public string RecordType { get; }

    public string? EditorId => Record.EditorID;

    public string? Name { get; }

    public IReadOnlySet<FormKey> Keywords { get; }

    public IReadOnlySet<int>? BipedSlots { get; }

    public IReadOnlySet<FormKey>? AttachParentSlots { get; }

    public IReadOnlyList<ObjectModProperty>? ObjectModProperties { get; }

    public IReadOnlyList<RecordCondition>? Conditions { get; }

    public IReadOnlyList<RecordIngredient>? Ingredients { get; }

    public IReadOnlyList<IReadOnlyList<NamingRuleName>>? NamingRuleSets { get; }

    public IReadOnlyList<FormKey>? FormListItems { get; }

    public IReadOnlyList<RecordItem>? Items { get; }

    public IReadOnlyList<RecordEffect>? Effects { get; }

    public IReadOnlySet<FormKey>? EffectKeywords { get; }

    public IMajorRecordGetter Record { get; }

    public double? Field(RecordField field) => _fields.TryGetValue(field, out var value) ? value : null;

    public FormKey? Link(RecordLink link) => _links.GetValueOrDefault(link);

    public bool? Flag(RecordFlagKind flag) => _flags.TryGetValue(flag, out var on) ? on : null;

    public IReadOnlySet<FormKey>? Entries(RecordList list) => _entries.GetValueOrDefault(list);

    public string? Trait(RecordTrait trait) => _traits.GetValueOrDefault(trait);

    public bool HasKeyword(string editorId) => _findKeyword(editorId) is { } keyword && Keywords.Contains(keyword);

    private static HashSet<T> Some<T>(Lcg random, IReadOnlyList<T> pool) => [.. pool.Where(_ => random.Next(2) == 0)];
}
