// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>Every part of a record copied as it reads when made, so a context over it works from a copy as one copying its record whole would.</summary>
/// <param name="record">The record copied.</param>
/// <param name="editorIds">The editor IDs <see cref="HasKeyword"/> is asked with.</param>
/// <param name="asBase">Whether it stands for a record as the load order leaves it, else for one as Edits leave it.</param>
internal sealed class FrozenRecord(IRecordContext record, IEnumerable<string> editorIds, bool asBase) : IRecordContext
{
    private readonly Dictionary<RecordField, double?> _fields = Enum.GetValues<RecordField>().ToDictionary(f => f, record.Field);
    private readonly Dictionary<RecordLink, FormKey?> _links = Enum.GetValues<RecordLink>().ToDictionary(l => l, record.Link);
    private readonly Dictionary<RecordFlagKind, bool?> _flags = Enum.GetValues<RecordFlagKind>().ToDictionary(f => f, record.Flag);
    private readonly Dictionary<RecordList, IReadOnlySet<FormKey>?> _entries = Enum.GetValues<RecordList>().ToDictionary(l => l, l => (IReadOnlySet<FormKey>?)Copy(record.Entries(l)));
    private readonly Dictionary<RecordTrait, string?> _traits = Enum.GetValues<RecordTrait>().ToDictionary(t => t, record.Trait);

    // each text at no index and the first few, as the samples give them
    private readonly Dictionary<(RecordText, int?), string?> _texts = Enum.GetValues<RecordText>()
        .SelectMany(t => new int?[] { null, 0, 1 }.Select(i => (t, i))).ToDictionary(k => k, k => record.Text(k.t, k.i));
    private readonly Dictionary<string, bool> _hasKeyword = editorIds.Distinct().ToDictionary(id => id, record.HasKeyword);

    public FormKey FormKey { get; } = record.FormKey;

    public ModKey Plugin { get; } = record.Plugin;

    public string RecordType { get; } = record.RecordType;

    public string? EditorId { get; } = record.EditorId;

    public string? Name { get; } = record.Name;

    public IReadOnlySet<FormKey> Keywords { get; } = Copy(record.Keywords)!;

    public IReadOnlySet<KeywordRef> KeywordRefs { get; } = Copy(record.KeywordRefs)!;

    public IRecordContext Base => asBase ? this : record.Base;

    public IReadOnlySet<int>? BipedSlots { get; } = Copy(record.BipedSlots);

    public IReadOnlySet<FormKey>? AttachParentSlots { get; } = Copy(record.AttachParentSlots);

    public IReadOnlyList<ObjectModProperty>? ObjectModProperties { get; } = record.ObjectModProperties?.ToList();

    public IReadOnlyList<RecordCondition>? Conditions { get; } = record.Conditions?.ToList();

    public IReadOnlyList<RecordIngredient>? Ingredients { get; } = record.Ingredients?.ToList();

    public IReadOnlyList<AddNamingRuleEntry> NamingRuleEntries { get; } = [.. record.NamingRuleEntries];

    public IReadOnlyList<IReadOnlyList<NamingRuleName>>? NamingRuleSets { get; } = record.NamingRuleSets?.ToList();

    public IReadOnlyList<FormKey>? FormListItems { get; } = record.FormListItems?.ToList();

    public IReadOnlyList<RecordItem>? Items { get; } = record.Items?.ToList();

    public IReadOnlyList<RecordEffect>? Effects { get; } = record.Effects?.ToList();

    public IReadOnlySet<FormKey>? EffectKeywords { get; } = Copy(record.EffectKeywords);

    public IReadOnlyDictionary<NpcStat, StatRange> StatRanges { get; } = record.StatRanges.ToDictionary();

    public IMajorRecordGetter Record { get; } = record.Record;

    public double? Field(RecordField field) => _fields[field];

    public FormKey? Link(RecordLink link) => _links[link];

    public bool? Flag(RecordFlagKind flag) => _flags[flag];

    public IReadOnlySet<FormKey>? Entries(RecordList list) => _entries[list];

    public string? Trait(RecordTrait trait) => _traits[trait];

    public string? Text(RecordText text, int? index) => _texts.GetValueOrDefault((text, index));

    public bool HasKeyword(string editorId) => _hasKeyword[editorId];

    private static HashSet<T>? Copy<T>(IReadOnlySet<T>? set) => set is null ? null : [.. set];
}
