// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>A record as rules applied one after another leave it, and the rule that last changed each part.</summary>
/// <param name="record">The record as the layer is handed it.</param>
/// <param name="modlist">Resolves keywords' editor IDs.</param>
public sealed class RuleRun(IRecordContext record, IModlistContext modlist)
{
    private readonly List<RuntimeEdit> _applied = [];
    private EffectiveContext? _current;
    private EffectiveRecord? _effective;

    /// <summary>The record as the rules so far leave it.</summary>
    public IRecordContext Current => _current ??= new EffectiveContext(record, _effective ??= EffectiveRecord.Of(record, _applied.Select(a => a.Edit)), modlist);

    /// <summary>Applies an installed rule when it matches the record as the rules so far leave it.</summary>
    /// <returns>Whether it matched; null when that cannot be told, and then it is not applied.</returns>
    public bool? Apply(Rule rule)
    {
        var matched = rule.Filter.Matches(Current, modlist);
        if (matched == true)
        {
            Apply(rule.Changes, rule.Source ?? throw new ArgumentException("An installed rule has the line it was read from", nameof(rule)));
        }
        return matched;
    }

    /// <summary>Applies changes outright, in order.</summary>
    public void Apply(IEnumerable<Change> changes, RuleSource source)
    {
        foreach (var change in changes)
        {
            _applied.Add(new RuntimeEdit(new Edit(record.FormKey, change), source));
        }
        _current = null;
        _effective = null;
    }

    /// <summary>What the rules change, each with the rule that last decided it; field arithmetic as the value it leaves, and no <see cref="FrameworkAction"/>, which is not simulated.</summary>
    public IEnumerable<RuntimeEdit> Edits()
    {
        var effective = _effective ??= EffectiveRecord.Of(record, _applied.Select(a => a.Edit));
        var before = record.Keywords.Select(k => (KeywordRef)new KeywordForm(k)).ToHashSet();
        RuleSource Last(Func<Change, bool> touches) => _applied.Last(a => touches(a.Edit.Change)).Source;
        foreach (var keyword in effective.Keywords.Where(k => !before.Contains(k)))
        {
            yield return Make(new AddKeyword(keyword), Last(c => c is AddKeyword add && add.Keyword == keyword));
        }
        foreach (var keyword in before.Where(k => !effective.Keywords.Contains(k)))
        {
            yield return Make(new RemoveKeyword(keyword), Last(c => c is RemoveKeyword remove && remove.Keyword == keyword));
        }
        if (effective.Name is { } name && name != record.Name)
        {
            yield return Make(new SetName(name), Last(c => c is SetName or AddNameTag));
        }
        foreach (var (field, value) in effective.Fields)
        {
            yield return Make(new SetField(field, value), Last(c => c switch
            {
                SetField set => set.Field == field,
                AddToField add => add.Field == field,
                MultiplyField multiply => multiply.Field == field,
                _ => false,
            }));
        }
        if (effective.BipedSlots is { } slots && record.BipedSlots is { } slotsBefore)
        {
            foreach (var slot in slots.Except(slotsBefore).Order())
            {
                yield return Make(new AddBipedSlot(slot), Last(c => c is AddBipedSlot add && add.Slot == slot));
            }
            foreach (var slot in slotsBefore.Except(slots).Order())
            {
                yield return Make(new RemoveBipedSlot(slot), Last(c => c is RemoveBipedSlot remove && remove.Slot == slot));
            }
        }
        foreach (var applied in _applied.Where(a => a.Edit.Change is DistributeItem or AddToFormList))
        {
            yield return applied;
        }
    }

    private RuntimeEdit Make(Change change, RuleSource source) => new(new Edit(record.FormKey, change), source);
}
