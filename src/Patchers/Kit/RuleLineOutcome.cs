// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>A record as rule lines leave it, applied one after another, and the line that last changed each part.</summary>
/// <param name="record">The record as the layer is handed it.</param>
public sealed class RuleLineOutcome(IRecordContext record)
{
    private readonly HashSet<FormKey> _keywords = [.. record.Keywords];
    private readonly Dictionary<FormKey, RuleSource> _keywordSources = [];
    private readonly Dictionary<RecordField, (double Value, RuleSource Source)> _fields = [];
    private readonly HashSet<int>? _slots = record.BipedSlots?.ToHashSet();
    private readonly Dictionary<int, RuleSource> _slotSources = [];
    private (string Name, RuleSource Source)? _name;

    /// <summary>Whether the record carries the keyword after the lines so far.</summary>
    public bool Has(FormKey keyword) => _keywords.Contains(keyword);

    /// <summary>Applies one line: keywords added, then removed, then the name, fields and slots, slots added before removed.</summary>
    public void Apply(
        RuleSource source, IEnumerable<FormKey> add, IEnumerable<FormKey> remove, string? name,
        IReadOnlyDictionary<RecordField, double> fields, IEnumerable<int> slotsAdd, IEnumerable<int> slotsRemove)
    {
        foreach (var keyword in add)
        {
            _keywords.Add(keyword);
            _keywordSources[keyword] = source;
        }
        foreach (var keyword in remove)
        {
            _keywords.Remove(keyword);
            _keywordSources[keyword] = source;
        }
        if (name is not null)
        {
            _name = (name, source);
        }
        foreach (var (field, value) in fields)
        {
            _fields[field] = (value, source);
        }
        if (_slots is null)
        {
            return;
        }
        foreach (var slot in slotsAdd)
        {
            _slots.Add(slot);
            _slotSources[slot] = source;
        }
        foreach (var slot in slotsRemove)
        {
            _slots.Remove(slot);
            _slotSources[slot] = source;
        }
    }

    /// <summary>What the lines change, each with the line that decided it.</summary>
    public IEnumerable<RuntimeEdit> Edits()
    {
        foreach (var keyword in _keywords.Where(k => !record.Keywords.Contains(k)))
        {
            yield return new RuntimeEdit(new Edit(record.FormKey, new AddKeyword(new KeywordForm(keyword))), _keywordSources[keyword]);
        }
        foreach (var keyword in record.Keywords.Where(k => !_keywords.Contains(k)))
        {
            yield return new RuntimeEdit(new Edit(record.FormKey, new RemoveKeyword(new KeywordForm(keyword))), _keywordSources[keyword]);
        }
        if (_name is { } name && name.Name != record.Name)
        {
            yield return new RuntimeEdit(new Edit(record.FormKey, new SetName(name.Name)), name.Source);
        }
        foreach (var (field, (value, source)) in _fields)
        {
            yield return new RuntimeEdit(new Edit(record.FormKey, new SetField(field, value)), source);
        }
        if (_slots is null || record.BipedSlots is not { } before)
        {
            yield break;
        }
        foreach (var slot in _slots.Except(before).Order())
        {
            yield return new RuntimeEdit(new Edit(record.FormKey, new AddBipedSlot(slot)), _slotSources[slot]);
        }
        foreach (var slot in before.Except(_slots).Order())
        {
            yield return new RuntimeEdit(new Edit(record.FormKey, new RemoveBipedSlot(slot)), _slotSources[slot]);
        }
    }
}
