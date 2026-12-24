// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Contract.Edits;

/// <summary>A record's context as changes leave it: their keywords, name, fields and slots in place of the load order's, changed in place.</summary>
/// <remarks>Reading from several threads is safe while no change applies. Each part reads through to the record it is made over until a change
/// first touches it, so that record must not change while this one is in use.</remarks>
/// <param name="record">The record as the load order leaves it.</param>
/// <param name="modlist">Resolves keywords named by editor ID; one the load order lacks is left out of <see cref="Keywords"/>.</param>
public sealed class EffectiveContext(IRecordContext record, IModlistContext modlist) : IRecordContext
{
    // a lazily read text the record lacks
    private static readonly string Absent = new('\0', 1);

    private readonly RecordEdits _edits = new(record);

    // null until a change touches the keywords
    private HashSet<FormKey>? _keywords;

    // null until read, and again once a keyword goes other than by adding a loaded one
    private List<string>? _loweredKeywordEditorIds;
    private string?[]? _traits;

    /// <summary>The record as given when it already is an effective one, else a new one over it.</summary>
    public static EffectiveContext From(IRecordContext record, IModlistContext modlist) => record as EffectiveContext ?? new(record, modlist);

    /// <summary>The record once the Edits that target it apply, in order.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="edits">Edits; those targeting other records are skipped.</param>
    /// <param name="modlist">Resolves keywords named by editor ID.</param>
    public static EffectiveContext Of(IRecordContext record, IEnumerable<Edit> edits, IModlistContext modlist)
    {
        var context = new EffectiveContext(record, modlist);
        foreach (var edit in edits)
        {
            if (edit.Target == record.FormKey)
            {
                context.Apply(edit.Change);
            }
        }
        return context;
    }

    /// <inheritdoc cref="IRecordContext.Possible"/>
    /// <remarks>Changes apply to it as well.</remarks>
    public EffectiveContext? Possible { get; set; } = record.Possible is { } possible ? new(possible, modlist) : null;

    IRecordContext? IRecordContext.Possible => Possible;

    /// <summary>Applies a change on top of those before it.</summary>
    /// <returns>Whether it touched the record; a change that sets a part counts even when it sets the value already there.</returns>
    public bool Apply(Change change)
    {
        Possible?.Apply(change);
        Changes++;
        change = _edits.Remapped(change);
        var part = _edits.Apply(change);
        switch (part)
        {
            case RecordPart.Keywords:
                if (change is AddKeyword { Keyword: KeywordForm added })
                {
                    if ((_keywords ??= Presized(record.Keywords)).Add(added.FormKey) && _loweredKeywordEditorIds is { } lowered && modlist.KeywordEditorId(added.FormKey) is { } editorId)
                    {
                        lowered.Add(AsciiText.Lower(editorId));
                    }
                }
                else
                {
                    Resolve();
                    _loweredKeywordEditorIds = null;
                }
                break;
            case RecordPart.Name:
                Name = _edits.Name;
                LoweredName = null;
                break;
            case RecordPart.None:
            case RecordPart.Description:
            case RecordPart.Text:
            case RecordPart.Field:
            case RecordPart.Link:
            case RecordPart.Flag:
            case RecordPart.BipedSlots:
            case RecordPart.AttachParentSlots:
            case RecordPart.Entries:
            case RecordPart.ObjectModProperties:
            case RecordPart.Effects:
            case RecordPart.Ingredients:
            case RecordPart.Conditions:
            case RecordPart.NamingRuleEntries:
            case RecordPart.FormListItems:
            case RecordPart.Items:
            case RecordPart.StatRanges:
                break;
            default:
                throw new System.Diagnostics.UnreachableException();
        }
        return part != RecordPart.None;
    }

    /// <inheritdoc/>
    public IReadOnlySet<KeywordRef> KeywordRefs => _edits.Keywords;

    /// <summary>The fields changes set, with their last values.</summary>
    public IReadOnlyDictionary<RecordField, double> ChangedFields => _edits.Fields;

    /// <summary>The links changes set, with their last forms.</summary>
    public IReadOnlyDictionary<RecordLink, FormKey?> ChangedLinks => _edits.Links;

    /// <summary>The flags changes set, with their last states.</summary>
    public IReadOnlyDictionary<RecordFlagKind, bool> ChangedFlags => _edits.Flags;

    /// <summary>The texts changes set here, with their last values; those of an effective record this one reads through to are not among them.</summary>
    public IReadOnlyDictionary<(RecordText Text, int? Index), string> ChangedTexts => _edits.Texts;

    /// <inheritdoc/>
    public string? Text(RecordText text, int? index) => _edits.Texts.TryGetValue((text, index), out var value) ? value : record.Text(text, index);

    /// <summary>The lists changes touched, each as <see cref="Entries"/> now gives it.</summary>
    public IEnumerable<RecordList> ChangedLists => _edits.Entries.Keys;

    // the effective record this one reads through to, whose read caches hold for this one while its own parts are unchanged
    private EffectiveContext? Below => record as EffectiveContext;

    /// <inheritdoc/>
    public IRecordContext Base => record.Base;

    /// <inheritdoc/>
    public FormKey FormKey => record.FormKey;

    /// <inheritdoc/>
    public ModKey Plugin => record.Plugin;

    /// <inheritdoc/>
    public string RecordType => record.RecordType;

    /// <inheritdoc/>
    public string? EditorId => record.EditorId;

    /// <inheritdoc/>
    public string? Name { get; private set; } = record.Name;

    /// <inheritdoc/>
    public IReadOnlySet<FormKey> Keywords => _keywords ?? record.Keywords;

    /// <inheritdoc/>
    public int Changes { get; private set; }

    /// <inheritdoc/>
    public IReadOnlySet<int>? BipedSlots => _edits.BipedSlots;

    /// <inheritdoc/>
    public IReadOnlySet<FormKey>? AttachParentSlots => _edits.AttachParentSlots;

    /// <inheritdoc/>
    public IReadOnlyList<ObjectModProperty>? ObjectModProperties => _edits.ObjectModProperties;

    /// <summary>Each form changes replaced in the record's links, with the form linked to in its place.</summary>
    public IReadOnlyDictionary<FormKey, FormKey> Replaced => _edits.Replaced;

    /// <inheritdoc/>
    public IReadOnlyList<RecordEffect>? Effects => _edits.Effects;

    /// <inheritdoc/>
    public IReadOnlyList<RecordCondition>? Conditions => _edits.Conditions;

    /// <inheritdoc/>
    public IReadOnlyList<RecordIngredient>? Ingredients => _edits.Ingredients;

    /// <inheritdoc/>
    public IReadOnlyList<AddNamingRuleEntry> NamingRuleEntries => _edits.NamingRuleEntries;

    /// <inheritdoc/>
    public IReadOnlyDictionary<NpcStat, StatRange> StatRanges => _edits.StatRanges;

    /// <inheritdoc/>
    public IReadOnlyList<IReadOnlyList<NamingRuleName>>? NamingRuleSets =>
        record.NamingRuleSets is not { } sets
            ? null
            : [.. NamingRuleNames.Sets(_edits.NamingRuleEntries), .. sets.Skip(record.NamingRuleEntries.Select(e => e.Set).Distinct().Count())];

    /// <inheritdoc/>
    public IReadOnlyList<FormKey>? FormListItems => _edits.FormListItems;

    /// <inheritdoc/>
    public IReadOnlyList<RecordItem>? Items => _edits.Items;

    /// <inheritdoc/>
    public double? Field(RecordField field) => _edits.Field(field);

    /// <inheritdoc/>
    public FormKey? Link(RecordLink link) => _edits.Link(link);

    /// <inheritdoc/>
    public bool? Flag(RecordFlagKind flag) => _edits.Flag(flag);

    /// <inheritdoc/>
    public IReadOnlySet<FormKey>? EffectKeywords => Effect is { } effect ? effect.Keywords : record.EffectKeywords;

    /// <inheritdoc/>
    public FormKey? CostliestEffect => record.CostliestEffect;

    /// <summary>The <see cref="CostliestEffect"/> as changes leave it, for <see cref="EffectKeywords"/>; null to read it as the load order leaves it.</summary>
    public EffectiveContext? Effect
    {
        get => field ?? Below?.Effect;
        init;
    }

    /// <inheritdoc/>
    public IReadOnlySet<FormKey>? Entries(RecordList list) => _edits.EntriesOf(list);

    /// <inheritdoc/>
    public string? Trait(RecordTrait trait)
    {
        if (trait == RecordTrait.Description && _edits.Description is { } description)
        {
            return description;
        }
        if (Below is { } below)
        {
            return below.Trait(trait);
        }
        // no other change touches a trait, so each is read from the record once
        var traits = _traits ??= new string?[Enum.GetValues<RecordTrait>().Length];
        return Known(traits[(int)trait] ??= record.Trait(trait) ?? Absent);
    }

    /// <inheritdoc/>
    public IMajorRecordGetter Record => record.Record;

    /// <inheritdoc/>
    public bool HasKeyword(string editorId) => HasKeyword(Named.GetOrAdd(editorId, static id => new RuntimeKeyword(id)), modlist.FindKeyword(editorId));

    // the runtime keywords asked for by editor ID, each made once
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, RuntimeKeyword> Named = new(StringComparer.Ordinal);

    /// <summary>The editor IDs of the keywords it carries, loaded ones first.</summary>
    public IEnumerable<string> KeywordEditorIds => Keywords.Select(modlist.KeywordEditorId).OfType<string>()
        .Concat(_edits.MayHoldRuntime ? _edits.Keywords.OfType<RuntimeKeyword>().Select(k => k.EditorId) : []);

    /// <summary>Whether it carries a keyword named by editor ID, given the loaded keyword that editor ID names, if any.</summary>
    internal bool HasKeyword(RuntimeKeyword keyword, FormKey? loaded) =>
        (_edits.MayHoldRuntime && _edits.Keywords.Contains(keyword)) || (loaded is { } form && Keywords.Contains(form));

    /// <summary>Whether it carries any of the loaded keywords.</summary>
    internal bool HasAnyKeyword(HashSet<FormKey> keywords)
    {
        if (_keywords is null && Below is { } below)
        {
            return below.HasAnyKeyword(keywords);
        }
        if (Keywords is HashSet<FormKey> held && held.Count < keywords.Count)
        {
            foreach (var keyword in held)
            {
                if (keywords.Contains(keyword))
                {
                    return true;
                }
            }
            return false;
        }
        var reading = Keywords;
        foreach (var keyword in keywords)
        {
            if (reading.Contains(keyword))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Its editor ID with A to Z lowered, as C's <c>tolower</c> lowers bytes; null when it has none.</summary>
    public string? LoweredEditorId => Below is { } below ? below.LoweredEditorId : Known(field ??= EditorId is { } editorId ? AsciiText.Lower(editorId) : Absent);

    /// <summary>Its name with A to Z lowered; null when it has none.</summary>
    public string? LoweredName
    {
        get => Below is { } below && ReferenceEquals(Name, below.Name) ? below.LoweredName : Known(field ??= Name is { } name ? AsciiText.Lower(name) : Absent);
        private set;
    }

    /// <summary>The editor IDs of the keywords it carries with A to Z lowered.</summary>
    public IReadOnlyList<string> LoweredKeywordEditorIds => LoweredKeywordEditorIdList;

    internal List<string> LoweredKeywordEditorIdList =>
        _keywords is null && !_edits.KeywordsChanged && Below is { } below ? below.LoweredKeywordEditorIdList : _loweredKeywordEditorIds ??= LowerKeywordEditorIds();

    private List<string> LowerKeywordEditorIds()
    {
        var lowered = new List<string>(Keywords.Count);
        foreach (var keyword in Keywords)
        {
            if (modlist.KeywordEditorId(keyword) is { } editorId)
            {
                lowered.Add(AsciiText.Lower(editorId));
            }
        }
        if (!_edits.MayHoldRuntime)
        {
            return lowered;
        }
        foreach (var keyword in _edits.Keywords)
        {
            if (keyword is RuntimeKeyword runtime)
            {
                lowered.Add(AsciiText.Lower(runtime.EditorId));
            }
        }
        return lowered;
    }

    private void Resolve()
    {
        var keywords = _keywords ??= [with(capacity: _edits.Keywords.Count + 16)];
        keywords.Clear();
        foreach (var keyword in _edits.Keywords)
        {
            switch (keyword)
            {
                case KeywordForm form:
                    keywords.Add(form.FormKey);
                    break;
                case RuntimeKeyword runtime when modlist.FindKeyword(runtime.EditorId) is { } loaded:
                    keywords.Add(loaded);
                    break;
                case RuntimeKeyword:
                    break;
                default:
                    throw new System.Diagnostics.UnreachableException();
            }
        }
    }

    // room for what a layer typically adds without growing
    private static HashSet<FormKey> Presized(IReadOnlySet<FormKey> keywords)
    {
        var set = new HashSet<FormKey>(keywords.Count + 16);
        set.UnionWith(keywords);
        return set;
    }

    private static string? Known(string text) => ReferenceEquals(text, Absent) ? null : text;
}
