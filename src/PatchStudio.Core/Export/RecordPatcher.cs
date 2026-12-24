// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Export;

/// <summary>Applies Edits to a copy of a record, as a plugin overriding it would carry them.</summary>
/// <param name="mutator">Changes records of the game.</param>
/// <param name="keywords">Resolves keywords to forms.</param>
/// <param name="modlist">The modlist.</param>
/// <param name="stored">The stored record a carried field of a record is copied from, by the record and the change carrying it; null when none is.</param>
internal sealed class RecordPatcher(
    IRecordMutator mutator, KeywordResolver keywords, IModlistContext modlist, Func<Mutagen.Bethesda.Plugins.FormKey, CarryField, IMajorRecordGetter?>? stored = null)
{
    /// <summary>Whether a plugin overriding the record can carry the Edit.</summary>
    public static bool CanCarry(IRecordMutator mutator, Edit edit, IRecordContext target) => edit.Change switch
    {
        AddKeyword or RemoveKeyword => RecordKeywords.Of(target.Record) is not null,
        SetName or AddNameTag => mutator.CanName(target.Record),
        SetDescription => mutator.HasDescription(target.Record),
        SetText set => mutator.HasText(target.Record, set.Text, set.Index),
        SetField set => mutator.CanSet(target.Record, set.Field),
        AddToField add => mutator.CanSet(target.Record, add.Field),
        MultiplyField multiply => mutator.CanSet(target.Record, multiply.Field),
        SetLink set => mutator.CanSetLink(target.Record, set.Link),
        SetRecordFlag set => mutator.CanSetFlag(target.Record, set.Flag),
        AddAttachParentSlot or RemoveAttachParentSlot => mutator.HasAttachParentSlots(target.Record),
        AddObjectModProperty add => mutator.CanCarry(target.Record, add.Property),
        RemoveObjectModProperty remove => mutator.CanCarry(target.Record, remove.Property),
        SwapObjectModPropertyForm or DropObjectModProperties => target.ObjectModProperties is not null,
        AddEntry add => mutator.HasEntries(target.Record, add.List),
        RemoveEntry remove => mutator.HasEntries(target.Record, remove.List),
        DistributeItem { Count: < short.MinValue or > short.MaxValue } when target.RecordType is "LeveledItem" or "LeveledNpc" or "LeveledSpell" => false,
        DistributeItem item => mutator.CanDistributeTo(target.Record) && (item.ChanceNone == 0 || mutator.HasEntryChances(target.Record)),
        RemoveItem or ClearItems => mutator.CanDistributeTo(target.Record),
        AddToFormList or RemoveFromFormList => mutator.IsFormList(target.Record),
        AddBipedSlot or RemoveBipedSlot => target.RecordType == "Armor" && target.BipedSlots is not null,
        AddNamingRuleEntry => mutator.HasNamingRules(target.Record),
        RenameObjectTemplates => mutator.HasObjectTemplates(target.Record),
        ReplaceLinks => true,
        AddEffect or RemoveEffect or ClearEffects or SetEffectValues or AddToEffectValues => mutator.HasEffects(target.Record),
        SetIngredient or RemoveIngredient or RemoveCondition => mutator.IsRecipe(target.Record),
        AddCondition add => mutator.IsRecipe(target.Record) && mutator.CanWrite(add.Condition),
        CarryField => true,
        FrameworkAction or HasTrait or NotTrait or SetStatRange => false,
    };

    /// <summary>The biped slots the Edits give a record and take off it, which its addons follow.</summary>
    public (IReadOnlySet<int> Added, IReadOnlySet<int> Removed) SlotChange(IRecordContext target, IReadOnlyList<Edit> edits)
    {
        if (target.BipedSlots is not { } before)
        {
            return (new HashSet<int>(), new HashSet<int>());
        }
        IReadOnlySet<int>? after;
        if (Carried(target, edits) is { Count: > 0 } carried)
        {
            var start = (IMajorRecord)target.Record.DeepCopy();
            CopyIn(start, carried);
            before = BipedSlotMask.Of(start) ?? new HashSet<int>();
            after = BipedSlotMask.Of(Patch(target, edits));
        }
        else
        {
            after = EffectiveContext.Of(target, edits, modlist).BipedSlots;
        }
        after ??= new HashSet<int>();
        return (after.Except(before).ToHashSet(), before.Except(after).ToHashSet());
    }

    /// <param name="target">The record as the load order leaves it.</param>
    /// <param name="edits">Edits targeting the record, in order.</param>
    /// <returns>A changed copy; the record itself is untouched.</returns>
    public IMajorRecord Patch(IRecordContext target, IReadOnlyList<Edit> edits)
    {
        var record = (IMajorRecord)target.Record.DeepCopy();
        Apply(record, target, edits);
        return record;
    }

    /// <summary>Applies Edits to an override of the record.</summary>
    /// <param name="record">The override, as the load order's version left it.</param>
    /// <param name="target">The record as the load order leaves it.</param>
    /// <param name="edits">Edits targeting the record, in order.</param>
    /// <remarks>A carried field replaces what the Edits before it made of the field, and those after it change it as they change any field.</remarks>
    public void Apply(IMajorRecord record, IRecordContext target, IReadOnlyList<Edit> edits)
    {
        var carried = Carried(target, edits);
        if (carried.Count == 0)
        {
            Change(record, target, edits);
            return;
        }
        CopyIn(record, carried);
        List<Edit> others = [.. edits.Where(e => e.Change is not CarryField)];
        if (others.Count == 0)
        {
            return;
        }
        var start = (IMajorRecord)record.DeepCopy();
        var from = new RecordContext(start, target.RecordType, target.Plugin, modlist.FindKeyword);
        Change(record, from, others);
        // the fields carried above some Edit, as only the Edits above them leave them
        foreach (var above in carried.Where(c => c.Below > 0).GroupBy(c => c.Below))
        {
            var after = start;
            if (above.Key < others.Count)
            {
                after = start.DeepCopy();
                Change(after, from, [.. others.Skip(above.Key)]);
            }
            foreach (var (field, _, _) in above)
            {
                FieldCopy.CopyIn(record, after, [field]);
            }
        }
    }

    // each field a stored record gives, by the last Edit carrying it, with how many Edits of other kinds are below that one
    private List<(string Field, int Below, IMajorRecordGetter Source)> Carried(IRecordContext target, IReadOnlyList<Edit> edits)
    {
        var last = new Dictionary<string, (int Below, CarryField Carry)>(StringComparer.Ordinal);
        var below = 0;
        foreach (var edit in edits)
        {
            if (edit.Change is CarryField carry)
            {
                last[carry.Field] = (below, carry);
            }
            else
            {
                below++;
            }
        }
        return [.. last.Values.Select(c => (c.Carry.Field, c.Below, Source: stored?.Invoke(target.FormKey, c.Carry))).Where(c => c.Source is not null).Select(c => (c.Field, c.Below, c.Source!))];
    }

    private static void CopyIn(IMajorRecord record, List<(string Field, int Below, IMajorRecordGetter Source)> carried)
    {
        foreach (var (field, _, source) in carried)
        {
            FieldCopy.CopyIn(record, source, [field]);
        }
    }

    // changes the record, which stands as the context gives it, as Edits carrying no field do
    private void Change(IMajorRecord record, IRecordContext target, IReadOnlyList<Edit> edits)
    {
        var effective = EffectiveContext.Of(target, edits, modlist);
        if (KeywordLists.IsKeyworded(record))
        {
            var wanted = effective.KeywordRefs.Select(keywords.Resolve).ToHashSet();
            var removed = target.Keywords.Where(k => !wanted.Contains(k)).ToList();
            var added = edits.Select(e => e.Change).OfType<AddKeyword>().Select(a => keywords.Resolve(a.Keyword))
                .Concat(effective.Replaced.Values)
                .Where(k => wanted.Contains(k) && !target.Keywords.Contains(k))
                .Distinct()
                .ToList();
            // pairs replace in place, so a swapped keyword does not shift the rest of the list
            foreach (var (old, keyword) in removed.Zip(added))
            {
                KeywordLists.Replace(record, old, keyword);
            }
            foreach (var old in removed.Skip(added.Count))
            {
                KeywordLists.Remove(record, old);
            }
            foreach (var keyword in added.Skip(removed.Count))
            {
                KeywordLists.Add(record, keyword);
            }
        }
        if (mutator.CanName(record) && effective.Name != target.Name)
        {
            mutator.SetName(record, effective.Name);
        }
        if (effective.Trait(RecordTrait.Description) is { } description && description != target.Trait(RecordTrait.Description))
        {
            mutator.SetDescription(record, description);
        }
        foreach (var ((text, index), value) in effective.ChangedTexts.Where(t => t.Value != target.Text(t.Key.Text, t.Key.Index)))
        {
            mutator.SetText(record, text, index, value);
        }
        if (effective.BipedSlots is { } slots && !slots.SetEquals(target.BipedSlots ?? new HashSet<int>()))
        {
            mutator.SetBipedSlots(record, BipedSlotFlags.Of(slots));
        }
        foreach (var (field, value) in effective.ChangedFields)
        {
            mutator.Set(record, field, value);
        }
        foreach (var (link, value) in effective.ChangedLinks)
        {
            mutator.SetLink(record, link, value);
        }
        foreach (var (flag, on) in effective.ChangedFlags)
        {
            mutator.SetFlag(record, flag, on);
        }
        // a list no edit can change, as replaced links change it, is left to the remapping below
        foreach (var list in effective.ChangedLists.Where(l => mutator.HasEntries(record, l)))
        {
            var wanted = effective.Entries(list)!;
            var before = target.Entries(list) ?? System.Collections.Frozen.FrozenSet<Mutagen.Bethesda.Plugins.FormKey>.Empty;
            // an addition keeps the rank its last Edit gave it
            var ranks = edits.Select(e => e.Change).OfType<AddEntry>().Where(a => a.List == list).GroupBy(a => a.Form).ToDictionary(g => g.Key, g => g.Last().Rank);
            List<(Mutagen.Bethesda.Plugins.FormKey, short)> added = [.. wanted.Except(before).Select(f => (f, ranks.GetValueOrDefault(f)))];
            List<Mutagen.Bethesda.Plugins.FormKey> removed = [.. before.Except(wanted)];
            if (added.Count > 0 || removed.Count > 0)
            {
                mutator.ChangeEntries(record, list, added, removed);
            }
        }
        if (effective.ObjectModProperties is { } wantedProperties && target.ObjectModProperties is { } propertiesBefore)
        {
            var removedProperties = Except(propertiesBefore, wantedProperties);
            var addedProperties = Except(wantedProperties, propertiesBefore);
            if (removedProperties.Count > 0 || addedProperties.Count > 0)
            {
                mutator.ChangeObjectModProperties(record, removedProperties, addedProperties);
            }
        }
        if (effective.Ingredients is { } ingredients && target.Ingredients is { } ingredientsBefore && !ingredients.SequenceEqual(ingredientsBefore))
        {
            mutator.SetIngredients(record, ingredients);
        }
        if (effective.Conditions is { } conditions && target.Conditions is { } conditionsBefore && !conditions.SequenceEqual(conditionsBefore))
        {
            mutator.SetConditions(record, conditions);
        }
        if (effective.Effects is { } effects && target.Effects is { } effectsBefore && !effects.SequenceEqual(effectsBefore))
        {
            mutator.SetEffects(record, effects);
        }
        if (effective.AttachParentSlots is { } wantedSlots && target.AttachParentSlots is { } slotsBefore && !wantedSlots.SetEquals(slotsBefore))
        {
            var addedSlots = edits.Select(e => e.Change).OfType<AddAttachParentSlot>().Select(a => a.Slot).Where(s => wantedSlots.Contains(s) && !slotsBefore.Contains(s)).Distinct().ToList();
            mutator.ChangeAttachParentSlots(record, addedSlots, [.. slotsBefore.Where(s => !wantedSlots.Contains(s))]);
        }
        foreach (var rename in edits.Select(e => e.Change).OfType<RenameObjectTemplates>().GroupBy(r => r.From).Select(g => g.Last()))
        {
            mutator.RenameObjectTemplates(record, rename.From, rename.To);
        }
        if (edits.Select(e => e.Change).OfType<AddNamingRuleEntry>().Distinct().ToList() is { Count: > 0 } entries)
        {
            mutator.AddNamingRuleEntries(record, [.. entries.Select(a => (a.Set, a.Order, a.Text, (IReadOnlyList<Mutagen.Bethesda.Plugins.FormKey>)[.. a.Keywords.Select(keywords.Resolve)]))]);
        }
        foreach (var edit in edits)
        {
            switch (edit.Change)
            {
                case DistributeItem { Once: true } item when mutator.Holds(record, item.Item):
                    break;
                case DistributeItem item:
                    mutator.Distribute(record, item);
                    break;
                case RemoveItem { First: true } remove:
                    var taken = false;
                    mutator.RemoveItems(record, (item, level, count) => !taken && (taken = remove.Takes(item, level, count)));
                    break;
                case RemoveItem remove:
                    mutator.RemoveItems(record, remove.Takes);
                    break;
                case ClearItems:
                    mutator.RemoveItems(record, static (_, _, _) => true);
                    break;
                case AddToFormList add:
                    mutator.AddToFormList(record, add.Item);
                    break;
                case RemoveFromFormList remove:
                    mutator.RemoveFromFormList(record, remove.Item);
                    break;
                default:
                    break;
            }
        }
        if (effective.Replaced.Count > 0)
        {
            record.RemapLinks(effective.Replaced);
        }
    }

    // what one list has beyond the other, counting repeats
    private static List<ObjectModProperty> Except(IReadOnlyList<ObjectModProperty> from, IReadOnlyList<ObjectModProperty> without)
    {
        var left = without.ToList();
        return [.. from.Where(p => !left.Remove(p))];
    }
}
