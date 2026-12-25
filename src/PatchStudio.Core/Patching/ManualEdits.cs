// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Import;
using PatchStudio.Core.Records;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <param name="Actions">The manual Edits taken back and added, as one undo step.</param>
/// <param name="Skipped">The records Edits were left out on because no installed writer can express them there.</param>
public sealed record ManualEditStep(IReadOnlyList<ProjectAction> Actions, IReadOnlyList<FormKey> Skipped);

public static class ManualEdits
{
    /// <summary>What the records hold once the project's Edits apply.</summary>
    /// <param name="records">The selected records, as the load order leaves them.</param>
    /// <param name="hand">The project's Edits, and those of the layer a step goes into.</param>
    /// <param name="modlist">The modlist, for the game and keywords.</param>
    /// <param name="writers">The installed writers, which decide whether the records can take a name.</param>
    public static ManualState State(IReadOnlyList<IRecordContext> records, HandEdits hand, IModlistContext modlist, IReadOnlyList<IWriter> writers)
    {
        var reader = RecordReaders.For(modlist.Release);
        var edits = hand.Replay.AllOn;
        var effective = records.Select(r => EffectiveContext.Of(r, edits[r.FormKey].Select(e => e.Edit), modlist)).ToList();
        string? Tag(FormKey record, NameTagPosition position) =>
            edits[record].Where(e => e.Origin.Own() is { ByHand: true }).Select(e => e.Edit.Change).OfType<AddNameTag>().LastOrDefault(t => t.Position == position)?.Text;
        var fields = Held<RecordField, double>(effective, (r, field) => reader.Get(r.Base.Record, field) is not null, (r, field) => reader.Stored(r.Base.Record, field, r.Field(field)!.Value));
        var links = Held<RecordLink, FormKey?>(effective, (r, link) => reader.HasLink(r.Base.Record, link), (r, link) => r.Link(link));
        var flags = Held<RecordFlagKind, bool>(effective, (r, flag) => reader.Flag(r.Base.Record, flag) is not null, (r, flag) => r.Flag(flag)!.Value);
        var attachSlotted = effective.Select(r => r.AttachParentSlots).OfType<IReadOnlySet<FormKey>>().ToList();
        var properties = effective.Select(r => r.ObjectModProperties).OfType<IReadOnlyList<ObjectModProperty>>().ToList();
        var slotted = effective.Select(r => r.BipedSlots).OfType<IReadOnlySet<int>>().ToList();
        return new ManualState(
            records.Any(r => edits[r.FormKey].Any(hand.Changeable)),
            records.Any(r => Expressible(new Edit(r.FormKey, new SetName("Name")), r, writers)),
            records.Select(r => edits[r.FormKey].Select(e => e.Edit.Change).OfType<SetName>().LastOrDefault()?.Name ?? r.Name).ToHashSet(),
            records.Select(r => Tag(r.FormKey, NameTagPosition.Prefix)).ToHashSet(),
            records.Select(r => Tag(r.FormKey, NameTagPosition.Suffix)).ToHashSet(),
            records.Any(r => Expressible(new Edit(r.FormKey, new SetDescription("Description")), r, writers)),
            effective.Select(r => r.Trait(RecordTrait.Description)).ToHashSet(),
            fields,
            links,
            flags,
            [.. BipedSlots.All.Select(n => new SlotHolding(n, modlist.Release.ToCategory(), slotted.Count(s => s.Contains(n))))],
            slotted.Count,
            attachSlotted.SelectMany(s => s).GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count()),
            attachSlotted.Count,
            properties.SelectMany(p => p.Distinct()).GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count()),
            properties.Count,
            [.. records.Where(r => r.ObjectModProperties is not null).SelectMany(r => ObjectModPropertyIds.Names(r.RecordType)).Distinct().Order(StringComparer.OrdinalIgnoreCase)],
            records.Any(r => Expressible(new Edit(r.FormKey, new SetStatRange(NpcStat.Health, new StatRange(1, 1))), r, writers)),
            Enum.GetValues<NpcStat>().ToDictionary(s => s, IReadOnlySet<StatRange?> (s) => effective.Select(r => r.StatRanges.GetValueOrDefault(s)).ToHashSet()));
    }

    /// <summary>Gives the records a name in place of their manual one; null takes the manual one back.</summary>
    public static ManualEditStep SetName(IReadOnlyList<IRecordContext> records, HandEdits hand, string? name, IReadOnlyList<IWriter> writers) =>
        Replace(records, hand, e => e.Change is SetName, r => name is null ? null : new Edit(r.FormKey, new SetName(name)), writers);

    /// <summary>Gives the records a description in place of their manual one; null takes the manual one back.</summary>
    public static ManualEditStep SetDescription(IReadOnlyList<IRecordContext> records, HandEdits hand, string? text, IReadOnlyList<IWriter> writers) =>
        Replace(records, hand, e => e.Change is SetDescription, r => text is null ? null : new Edit(r.FormKey, new SetDescription(text)), writers);

    /// <summary>Gives the records a range for a stat in place of their manual one; null takes the manual one back.</summary>
    public static ManualEditStep SetStatRange(IReadOnlyList<IRecordContext> records, HandEdits hand, NpcStat stat, StatRange? range, IReadOnlyList<IWriter> writers) =>
        Replace(records, hand, e => e.Change is SetStatRange set && set.Stat == stat, r => range is null ? null : new Edit(r.FormKey, new SetStatRange(stat, range)), writers);

    /// <summary>Gives the records a tag on one side of the name in place of their manual one; null takes the manual one back.</summary>
    public static ManualEditStep SetTag(
        IReadOnlyList<IRecordContext> records, HandEdits hand, NameTagPosition position, string? text, IReadOnlyList<IWriter> writers) =>
        Replace(records, hand, e => e.Change is AddNameTag tag && tag.Position == position, r => text is null ? null : new Edit(r.FormKey, new AddNameTag(position, text)), writers);

    /// <summary>Sets a field on the records in place of their manual value, rounded where it holds a whole number; null takes the manual value back.</summary>
    public static ManualEditStep SetField(
        IReadOnlyList<IRecordContext> records, HandEdits hand, RecordField field, double? value, IReadOnlyList<IWriter> writers) =>
        Replace(records, hand, e => e.Change is SetField set && set.Field == field, r => value is { } v ? new Edit(r.FormKey, new SetField(field, Whole(r.Record, field, v))) : null, writers);

    // a field holding decimals keeps the number as given, not the float nearest it
    private static double Whole(IMajorRecordGetter record, RecordField field, double value)
    {
        const double Half = 0.5;
        var reader = RecordReaders.Of(record);
        return reader.Stored(record, field, Half) == Half ? value : reader.Stored(record, field, value);
    }

    /// <summary>Sets a link on the records in place of their manual one; a null form empties it.</summary>
    public static ManualEditStep SetLink(IReadOnlyList<IRecordContext> records, HandEdits hand, RecordLink link, FormKey? value, IReadOnlyList<IWriter> writers) =>
        Replace(records, hand, e => ChangeParts.Decides(e.Change, new(ChangePartKind.Link, link)), r => new Edit(r.FormKey, new SetLink(link, value)), writers);

    /// <summary>
    /// Takes a Fallout 4 object mod property off the records carrying it and gives them another in its place, both or neither for each record.
    /// With no old property, adds to every mod whose type takes the name; with no new one, only takes off.
    /// </summary>
    public static ManualEditStep ChangeObjectModProperty(
        IReadOnlyList<IRecordContext> records, HandEdits hand, ObjectModProperty? old, ObjectModProperty? added, IModlistContext modlist, IReadOnlyList<IWriter> writers)
    {
        var edits = hand.Replay.AllOn;
        static bool Touches(Edit e, ObjectModProperty? property) =>
            property is not null && ChangeParts.Decides(e.Change, new(ChangePartKind.ObjectModProperty, property));
        var actions = new List<ProjectAction>();
        List<FormKey> skipped = [];
        foreach (var record in records.Where(r => r.ObjectModProperties is not null && (added is null || ObjectModPropertyIds.Id(r.RecordType, added.Name) is not null)))
        {
            var all = edits[record.FormKey].ToList();
            if (old is not null && !EffectiveContext.Of(record, all.Select(e => e.Edit), modlist).ObjectModProperties!.Contains(old))
            {
                continue;
            }
            var manual = all.Where(e => hand.Changeable(e) && (Touches(e.Edit, old) || Touches(e.Edit, added))).ToList();
            // an Edit only where the record would otherwise not be as asked
            var without = EffectiveContext.Of(record, all.Except(manual).Select(e => e.Edit), modlist).ObjectModProperties!;
            List<Edit> made =
            [
                .. old is not null && old != added && without.Contains(old) ? [new Edit(record.FormKey, new RemoveObjectModProperty(old))] : Array.Empty<Edit>(),
                .. added is not null && !without.Contains(added) ? [new Edit(record.FormKey, new AddObjectModProperty(added))] : Array.Empty<Edit>(),
            ];
            if (made.Any(edit => !Expressible(edit, record, writers)))
            {
                skipped.Add(record.FormKey);
                continue;
            }
            actions.AddRange(TakeBack(hand, manual));
            actions.AddRange(made.Select(e => new AddRule(e)));
        }
        return new ManualEditStep(actions, skipped);
    }

    /// <summary>
    /// Links the records that link to one form to another in its place, in place of their manual replacement of it; those with a link to it
    /// that cannot hold the other form are skipped.
    /// </summary>
    public static ManualEditStep ReplaceLinks(
        IReadOnlyList<IRecordContext> records, HandEdits hand, FormKey from, IMajorRecordGetter to, IReadOnlyList<IWriter> writers)
    {
        var linking = records.Where(r => RecordLinkTargets.Of(r.Record).Contains(from)).ToList();
        var held = linking.Where(r => RecordLinkTargets.CanHold(r.Record, from, to)).ToList();
        var step = Replace(held, hand, e => ChangeParts.Decides(e.Change, new(ChangePartKind.LinksTo, from)), r => new Edit(r.FormKey, new ReplaceLinks(from, to.FormKey)), writers);
        return step with { Skipped = [.. step.Skipped, .. linking.Except(held).Select(r => r.FormKey)] };
    }

    /// <summary>Turns a flag on or off on the records, in place of their manual change to it; records without the flag are left out.</summary>
    public static ManualEditStep SetRecordFlag(
        IReadOnlyList<IRecordContext> records, HandEdits hand, RecordFlagKind flag, bool on, IModlistContext modlist, IReadOnlyList<IWriter> writers) =>
        Hold(records.Where(r => r.Flag(flag) is not null), hand, modlist, writers, new(ChangePartKind.Flag, flag), r => r.Flag(flag) == on, new SetRecordFlag(flag, on));

    /// <summary>Gives the records a biped slot or takes it off, in place of their manual change to it; records without slots are left out.</summary>
    public static ManualEditStep SetSlot(IReadOnlyList<IRecordContext> records, HandEdits hand, int slot, bool held, IModlistContext modlist, IReadOnlyList<IWriter> writers) =>
        Hold(records.Where(r => r.BipedSlots is not null), hand, modlist, writers, new(ChangePartKind.BipedSlot, slot), r => r.BipedSlots!.Contains(slot) == held, held ? new AddBipedSlot(slot) : new RemoveBipedSlot(slot));

    /// <summary>Gives the records an attach parent slot or takes it off, in place of their manual change to it; records without slots are left out.</summary>
    public static ManualEditStep SetAttachParentSlot(IReadOnlyList<IRecordContext> records, HandEdits hand, FormKey slot, bool held, IModlistContext modlist, IReadOnlyList<IWriter> writers) =>
        Hold(
            records.Where(r => r.AttachParentSlots is not null), hand, modlist, writers, new(ChangePartKind.AttachParentSlot, slot),
            r => r.AttachParentSlots!.Contains(slot) == held, held ? new AddAttachParentSlot(slot) : new RemoveAttachParentSlot(slot));

    /// <summary>
    /// Puts a faction, perk or spell in the NPCs' list or takes it out, in place of their manual change to it, as runtime frameworks and the
    /// project's other Edits leave them; other records are left out.
    /// </summary>
    /// <param name="records">The records, as the load order leaves them.</param>
    /// <param name="hand">The project's Edits, and those of the layer a step goes into.</param>
    /// <param name="baseline">What runtime frameworks do to a record.</param>
    /// <param name="list">The list.</param>
    /// <param name="form">The faction, perk or spell.</param>
    /// <param name="held">Whether the NPCs are to hold it.</param>
    /// <param name="modlist">Resolves keywords named by editor ID.</param>
    /// <param name="writers">The installed writers.</param>
    public static ManualEditStep SetEntry(
        IReadOnlyList<IRecordContext> records, HandEdits hand, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline, RecordList list, FormKey form, bool held,
        IModlistContext modlist, IReadOnlyList<IWriter> writers) =>
        Hold(
            records.Where(NpcEntries.Applies), hand, writers, e => ChangeParts.Decides(e.Change, new(ChangePartKind.Entry, (list, form))),
            (r, kept) => EffectiveContext.Of(r, kept.Concat(baseline(r)).Select(e => e.Edit), modlist).Entries(list)!.Contains(form) == held,
            held ? new AddEntry(list, form) : new RemoveEntry(list, form));

    /// <summary>
    /// Gives the NPCs an item or takes every entry of it out of their inventories, in place of their manual changes to it, as runtime frameworks
    /// and the project's other Edits leave them; other records are left out.
    /// </summary>
    /// <param name="records">The records, as the load order leaves them.</param>
    /// <param name="hand">The project's Edits, and those of the layer a step goes into.</param>
    /// <param name="baseline">What runtime frameworks do to a record.</param>
    /// <param name="item">The item.</param>
    /// <param name="held">Whether the NPCs are to hold it.</param>
    /// <param name="count">How many an NPC without it is given.</param>
    /// <param name="writers">The installed writers.</param>
    public static ManualEditStep SetItem(
        IReadOnlyList<IRecordContext> records, HandEdits hand, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline, FormKey item, bool held, int count,
        IReadOnlyList<IWriter> writers) =>
        Hold(
            records.Where(NpcEntries.Applies), hand, writers, e => e.Change switch { DistributeItem given => given.Item == item, RemoveItem taken => taken.Item == item, _ => false },
            (r, kept) => NpcEntries.Of(r, [.. kept, .. baseline(r)])!.Holds(item) == held,
            held ? new DistributeItem(item, Count: count) : new RemoveItem(item));

    // each member some record has, with the values the records having it hold
    private static Dictionary<TKey, IReadOnlySet<TValue>> Held<TKey, TValue>(IReadOnlyList<EffectiveContext> records, Func<EffectiveContext, TKey, bool> has, Func<EffectiveContext, TKey, TValue> value)
        where TKey : struct, Enum =>
        Enum.GetValues<TKey>()
            .Select(key => (Key: key, Values: records.Where(r => has(r, key)).Select(r => value(r, key)).ToHashSet()))
            .Where(m => m.Values.Count > 0)
            .ToDictionary(m => m.Key, m => (IReadOnlySet<TValue>)m.Values);

    // the change in place of the records' manual Edits of the part, made only where a record would otherwise not be as asked
    private static ManualEditStep Hold(
        IEnumerable<IRecordContext> records, HandEdits hand, IModlistContext modlist, IReadOnlyList<IWriter> writers,
        ChangePart part, Func<EffectiveContext, bool> asAsked, Change change) =>
        Hold(records, hand, writers, e => ChangeParts.Decides(e.Change, part), (r, kept) => asAsked(EffectiveContext.Of(r, kept.Select(e => e.Edit), modlist)), change);

    // the change in place of the records' manual Edits the same as it, made only where a record, with its other Edits, would otherwise not be as asked
    private static ManualEditStep Hold(
        IEnumerable<IRecordContext> records, HandEdits hand, IReadOnlyList<IWriter> writers,
        Func<Edit, bool> same, Func<IRecordContext, IReadOnlyList<AppliedEdit>, bool> asAsked, Change change)
    {
        Edit? Make(IRecordContext record) =>
            asAsked(record, [.. hand.Through(record.FormKey).Where(e => !(hand.Changeable(e) && same(e.Edit)))])
                ? null
                : new Edit(record.FormKey, change);
        return Replace([.. records], hand, same, Make, writers);
    }

    /// <summary>Takes back every manual Edit on the records.</summary>
    public static IReadOnlyList<ProjectAction> Clear(HandEdits hand, IReadOnlySet<FormKey> records) =>
        [.. TakeBack(hand, records.SelectMany(r => hand.Replay.AllOn[r]))];

    /// <summary>Takes back Edits made by hand: a rule of one record loses them, and goes once it has none; a rule over more records stays, for
    /// a newer one to override. Edits not made by hand in the layer a step goes into are left be.</summary>
    public static IReadOnlyList<ProjectAction> TakeBack(HandEdits hand, IEnumerable<AppliedEdit> edits) => [.. TakeBackEach(hand, edits)];

    private static IEnumerable<ProjectAction> TakeBackEach(HandEdits hand, IEnumerable<AppliedEdit> edits)
    {
        foreach (var made in edits.Where(hand.Changeable).GroupBy<AppliedEdit, Rule>(e => e.Origin.Own()!.Rule, ReferenceEqualityComparer.Instance))
        {
            var rule = made.Key;
            if (RuleScope.Forms(rule.Filter) is not { Count: 1 })
            {
                continue;
            }
            var left = rule.Changes.ToList();
            foreach (var edit in made)
            {
                left.Remove(edit.Edit.Change);
            }
            yield return new RemoveRule(rule);
            if (left.Count > 0)
            {
                yield return new AddRule(rule with { Changes = left });
            }
        }
    }

    // a record no writer can express the new Edit on keeps its old ones
    private static ManualEditStep Replace(
        IReadOnlyList<IRecordContext> records, HandEdits hand, Func<Edit, bool> same, Func<IRecordContext, Edit?> make, IReadOnlyList<IWriter> writers)
    {
        var actions = new List<ProjectAction>();
        List<FormKey> skipped = [];
        foreach (var record in records)
        {
            var edit = make(record);
            if (edit is not null && !Expressible(edit, record, writers))
            {
                skipped.Add(record.FormKey);
                continue;
            }
            actions.AddRange(TakeBack(hand, hand.Replay.AllOn[record.FormKey].Where(e => same(e.Edit))));
            if (edit is not null)
            {
                actions.Add(new AddRule(edit));
            }
        }
        return new ManualEditStep(actions, skipped);
    }

    private static bool Expressible(Edit edit, IRecordContext record, IReadOnlyList<IWriter> writers) =>
        writers.Any(w => Export.Expressibility.Expressible(w, edit, record));
}
