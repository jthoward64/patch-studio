// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Records;

/// <summary>A record as the load order leaves it, for Traits, Recipes and writers.</summary>
/// <param name="record">The winning record.</param>
/// <param name="recordType">The record type's name.</param>
/// <param name="plugin">The plugin whose version wins.</param>
/// <param name="findKeyword">Resolves a keyword editor ID in the load order.</param>
/// <param name="effects">Follows the record to the effect it carries; null where the host cannot.</param>
public sealed class RecordContext(IMajorRecordGetter record, string recordType, ModKey plugin, Func<string, FormKey?> findKeyword, EffectKeywords? effects = null) : IRecordContext
{
    private readonly Lazy<CarriedEffect?> _effect = new(() => effects?.Of(record));

    public FormKey FormKey => record.FormKey;

    public ModKey Plugin => plugin;

    public string RecordType => recordType;

    public string? EditorId => record.EditorID;

    public string? Name => RecordReaders.Of(record).Name(record);

    public IReadOnlySet<FormKey> Keywords { get; } = RecordKeywords.Of(record) ?? new HashSet<FormKey>();

    public IReadOnlySet<int>? BipedSlots { get; } = BipedSlotMask.Of(record);

    public double? Field(RecordField field) => RecordReaders.Of(record).Get(record, field);

    public FormKey? Link(RecordLink link) => RecordReaders.Of(record).Link(record, link);

    public bool? Flag(RecordFlagKind flag) => RecordReaders.Of(record).Flag(record, flag);

    public IReadOnlySet<FormKey>? AttachParentSlots { get; } = RecordReaders.Of(record).AttachParentSlots(record);

    public IReadOnlyList<ObjectModProperty>? ObjectModProperties { get; } = RecordReaders.Of(record).ObjectModProperties(record);

    public IReadOnlyList<RecordEffect>? Effects { get; } = RecordReaders.Of(record).Effects(record);

    public IReadOnlyList<RecordCondition>? Conditions => RecordReaders.Of(record).Conditions(record);

    public IReadOnlyList<RecordIngredient>? Ingredients => RecordReaders.Of(record).Ingredients(record);

    public IReadOnlySet<FormKey>? Entries(RecordList list) => RecordReaders.Of(record).Entries(record, list);

    public IReadOnlyList<IReadOnlyList<NamingRuleName>>? NamingRuleSets => field ??= RecordReaders.Of(record).NamingRuleSets(record);

    public IReadOnlyList<FormKey>? FormListItems => recordType == "FormList" ? RecordReaders.Of(record).FormListItems(record) : null;

    // the game holds a leveled list's levels and counts unsigned
    public IReadOnlyList<RecordItem>? Items => recordType switch
    {
        "LeveledItem" or "LeveledNpc" or "LeveledSpell" => [.. RecordReaders.Of(record).Contents(record).Select(e => new RecordItem(e.Item, (ushort)e.Level, (ushort)e.Count))],
        "Container" or "Npc" => [.. RecordReaders.Of(record).Contents(record).Select(e => new RecordItem(e.Item, null, e.Count))],
        "Outfit" => [.. RecordReaders.Of(record).Contents(record).Select(e => new RecordItem(e.Item, null, null))],
        _ => null,
    };

    public string? Trait(RecordTrait trait) => RecordReaders.Of(record).Trait(record, trait);

    public string? Text(Contract.Edits.RecordText text, int? index) => RecordReaders.Of(record).Text(record, text, index);

    public IReadOnlySet<FormKey>? EffectKeywords => _effect.Value?.Keywords;

    public FormKey? CostliestEffect => _effect.Value?.Effect;

    public IMajorRecordGetter Record => record;

    public bool HasKeyword(string editorId) => findKeyword(editorId) is { } keyword && Keywords.Contains(keyword);
}
