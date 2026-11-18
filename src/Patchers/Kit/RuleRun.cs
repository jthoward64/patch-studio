// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>A record as rules applied one after another leave it, and the rule that last changed each part.</summary>
/// <param name="record">The record as the layer is handed it.</param>
/// <param name="modlist">Resolves keywords' editor IDs.</param>
public sealed class RuleRun(IRecordContext record, IModlistContext modlist)
{
    // the last change to touch a part decides it, whether it adds or removes
    private readonly Dictionary<KeywordRef, RuleSource> _keywords = [with(capacity: 16)];
    private readonly Dictionary<RecordField, RuleSource> _fields = [];
    private readonly Dictionary<RecordLink, RuleSource> _links = [];
    private readonly Dictionary<RecordFlagKind, RuleSource> _flags = [];
    private readonly Dictionary<FormKey, RuleSource> _attachSlots = [];
    private readonly Dictionary<ObjectModProperty, RuleSource> _properties = [];

    // the last change to each list entry, with the rank an addition gave it
    private readonly Dictionary<(RecordList List, FormKey Form), (short Rank, RuleSource Source)> _entries = [];
    private readonly Dictionary<int, RuleSource> _slots = [];
    private readonly List<RuntimeEdit> _listed = [];
    private readonly List<RuleMatch> _matches = [];
    private RuleSource? _name;

    /// <summary>The record as the rules so far leave it.</summary>
    public EffectiveContext Current { get; } = new(record, modlist);

    /// <summary>Every rule applied, in order, and those whose match could not be told; each change a later rule overrides names that rule.</summary>
    public IReadOnlyList<RuleMatch> Matches =>
    [
        .. _matches.Select(m => m.Decided
            ? m with { Changes = [.. m.Changes.Select(c => c.OverriddenBy is null && Winner(c.Change) is { } winner && winner != m.Source ? c with { OverriddenBy = winner } : c)] }
            : m),
    ];

    /// <summary>Applies an installed rule when it matches the record as the rules so far leave it.</summary>
    /// <returns>Whether it matched; null when that cannot be told, and then it is not applied.</returns>
    public bool? Apply(CompiledRule rule)
    {
        var matched = rule.Matches(Current);
        var source = rule.Rule.Source ?? throw new ArgumentException("An installed rule has the line it was read from", nameof(rule));
        if (matched == true)
        {
            Apply(rule.Rule.Changes, source);
        }
        else if (matched is null)
        {
            Undecided(rule.Rule.Changes, source);
        }
        return matched;
    }

    /// <summary>Notes a rule whose match cannot be told, without applying it.</summary>
    /// <param name="changes">What it would do.</param>
    /// <param name="source">The rule.</param>
    public void Undecided(IReadOnlyList<Change> changes, RuleSource source) => _matches.Add(new RuleMatch(source, [.. changes.Select(c => new MatchedChange(c))], Decided: false));

    /// <summary>Notes a rule that matches but gives way whole to another, as a framework that applies only one of its rules does, without applying it.</summary>
    /// <param name="changes">What it would do.</param>
    /// <param name="source">The rule.</param>
    /// <param name="by">The rule applied instead.</param>
    public void Overridden(IReadOnlyList<Change> changes, RuleSource source, RuleSource by) =>
        _matches.Add(new RuleMatch(source, [.. changes.Select(c => new MatchedChange(c, by))]));

    /// <summary>Applies changes outright, in order.</summary>
    public void Apply(IReadOnlyList<Change> changes, RuleSource source)
    {
        // one line applied in steps is one match
        if (_matches is [.., { Decided: true } last] && last.Source == source)
        {
            _matches[^1] = last with { Changes = [.. last.Changes, .. changes.Select(c => new MatchedChange(c))] };
        }
        else
        {
            _matches.Add(new RuleMatch(source, [.. changes.Select(c => new MatchedChange(c))]));
        }
        foreach (var change in changes)
        {
            Current.Apply(change);
            switch (change)
            {
                case AddKeyword add:
                    _keywords[add.Keyword] = source;
                    break;
                case RemoveKeyword remove:
                    _keywords[remove.Keyword] = source;
                    break;
                case SetName or AddNameTag:
                    _name = source;
                    break;
                case SetField set:
                    _fields[set.Field] = source;
                    break;
                case AddToField add:
                    _fields[add.Field] = source;
                    break;
                case MultiplyField multiply:
                    _fields[multiply.Field] = source;
                    break;
                case SetLink set:
                    _links[set.Link] = source;
                    break;
                case SetRecordFlag set:
                    _flags[set.Flag] = source;
                    break;
                case AddEntry add:
                    _entries[(add.List, add.Form)] = (add.Rank, source);
                    break;
                case RemoveEntry remove:
                    _entries[(remove.List, remove.Form)] = (0, source);
                    break;
                case AddAttachParentSlot add:
                    _attachSlots[add.Slot] = source;
                    break;
                case AddObjectModProperty add:
                    _properties[add.Property] = source;
                    break;
                case RemoveObjectModProperty remove:
                    _properties[remove.Property] = source;
                    break;
                case RemoveAttachParentSlot remove:
                    _attachSlots[remove.Slot] = source;
                    break;
                case AddBipedSlot add:
                    _slots[add.Slot] = source;
                    break;
                case RemoveBipedSlot remove:
                    _slots[remove.Slot] = source;
                    break;
                case DistributeItem or AddToFormList:
                    _listed.Add(new RuntimeEdit(new Edit(record.FormKey, change), source));
                    break;
                case FrameworkAction:
                    break;
                default:
                    throw new System.Diagnostics.UnreachableException();
            }
        }
    }

    /// <summary>What the rules change, each with the rule that last decided it; field arithmetic as the value it leaves, and no <see cref="FrameworkAction"/>, which is not simulated.</summary>
    public IEnumerable<RuntimeEdit> Edits()
    {
        var keywords = Current.KeywordRefs;
        bool Before(KeywordRef keyword) => keyword is KeywordForm form && record.Keywords.Contains(form.FormKey);
        foreach (var keyword in keywords.Where(k => !Before(k)))
        {
            yield return Make(new AddKeyword(keyword), _keywords[keyword]);
        }
        foreach (var keyword in record.Keywords.Select(k => new KeywordForm(k)).Where(k => !keywords.Contains(k)))
        {
            yield return Make(new RemoveKeyword(keyword), _keywords[keyword]);
        }
        if (Current.Name is { } name && name != record.Name)
        {
            yield return Make(new SetName(name), _name!);
        }
        foreach (var (field, value) in Current.ChangedFields)
        {
            yield return Make(new SetField(field, value), _fields[field]);
        }
        foreach (var (link, value) in Current.ChangedLinks.Where(l => l.Value != record.Link(l.Key)))
        {
            yield return Make(new SetLink(link, value), _links[link]);
        }
        foreach (var (flag, on) in Current.ChangedFlags.Where(f => f.Value != record.Flag(f.Key)))
        {
            yield return Make(new SetRecordFlag(flag, on), _flags[flag]);
        }
        foreach (var list in _entries.Keys.Select(k => k.List).Distinct())
        {
            if (Current.Entries(list) is not { } entries || record.Entries(list) is not { } entriesBefore)
            {
                continue;
            }
            foreach (var form in entries.Except(entriesBefore))
            {
                var (rank, source) = _entries[(list, form)];
                yield return Make(new AddEntry(list, form, rank), source);
            }
            foreach (var form in entriesBefore.Except(entries))
            {
                yield return Make(new RemoveEntry(list, form), _entries[(list, form)].Source);
            }
        }
        if (Current.ObjectModProperties is { } properties && record.ObjectModProperties is { } propertiesBefore)
        {
            var left = properties.ToList();
            foreach (var gone in propertiesBefore.Where(p => !left.Remove(p)))
            {
                yield return Make(new RemoveObjectModProperty(gone), _properties[gone]);
            }
            var before = propertiesBefore.ToList();
            foreach (var added in properties.Where(p => !before.Remove(p)))
            {
                yield return Make(new AddObjectModProperty(added), _properties[added]);
            }
        }
        if (Current.AttachParentSlots is { } attachSlots && record.AttachParentSlots is { } attachSlotsBefore)
        {
            foreach (var slot in attachSlots.Except(attachSlotsBefore))
            {
                yield return Make(new AddAttachParentSlot(slot), _attachSlots[slot]);
            }
            foreach (var slot in attachSlotsBefore.Except(attachSlots))
            {
                yield return Make(new RemoveAttachParentSlot(slot), _attachSlots[slot]);
            }
        }
        if (Current.BipedSlots is { } slots && record.BipedSlots is { } slotsBefore)
        {
            foreach (var slot in slots.Except(slotsBefore).Order())
            {
                yield return Make(new AddBipedSlot(slot), _slots[slot]);
            }
            foreach (var slot in slotsBefore.Except(slots).Order())
            {
                yield return Make(new RemoveBipedSlot(slot), _slots[slot]);
            }
        }
        foreach (var listed in _listed)
        {
            yield return listed;
        }
    }

    // the rule that last changed the part a change touches; null for changes that add alongside one another
    private RuleSource? Winner(Change change) => change switch
    {
        AddKeyword add => _keywords[add.Keyword],
        RemoveKeyword remove => _keywords[remove.Keyword],
        SetName or AddNameTag => _name,
        SetField set => _fields[set.Field],
        AddToField add => _fields[add.Field],
        MultiplyField multiply => _fields[multiply.Field],
        SetLink set => _links[set.Link],
        SetRecordFlag set => _flags[set.Flag],
        AddEntry add => _entries[(add.List, add.Form)].Source,
        RemoveEntry remove => _entries[(remove.List, remove.Form)].Source,
        AddAttachParentSlot add => _attachSlots[add.Slot],
        RemoveAttachParentSlot remove => _attachSlots[remove.Slot],
        AddObjectModProperty add => _properties[add.Property],
        RemoveObjectModProperty remove => _properties[remove.Property],
        AddBipedSlot add => _slots[add.Slot],
        RemoveBipedSlot remove => _slots[remove.Slot],
        DistributeItem or AddToFormList or FrameworkAction => null,
        _ => throw new System.Diagnostics.UnreachableException(),
    };

    private RuntimeEdit Make(Change change, RuleSource source) => new(new Edit(record.FormKey, change), source);
}
