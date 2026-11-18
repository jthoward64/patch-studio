// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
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
    /// <param name="replay">The project's Edits.</param>
    /// <param name="release">The game, for reading fields.</param>
    /// <param name="writers">The installed writers, which decide whether the records can take a name.</param>
    public static ManualState State(IReadOnlyList<IRecordContext> records, ReplayResult replay, GameRelease release, IReadOnlyList<IWriter> writers)
    {
        var reader = RecordReaders.For(release);
        var edits = replay.Edits.ToLookup(e => e.Edit.Target);
        string? Tag(FormKey record, NameTagPosition position) =>
            edits[record].Where(e => e.Origin is ManualOrigin).Select(e => e.Edit.Change).OfType<AddNameTag>().LastOrDefault(t => t.Position == position)?.Text;
        var fields = new Dictionary<RecordField, IReadOnlySet<double>>();
        foreach (var field in Enum.GetValues<RecordField>())
        {
            var values = records.Where(r => reader.Get(r.Record, field) is not null)
                .Select(r => edits[r.FormKey].Select(e => e.Edit.Change).OfType<SetField>().LastOrDefault(f => f.Field == field)?.Value ?? reader.Get(r.Record, field)!.Value)
                .ToHashSet();
            if (values.Count > 0)
            {
                fields[field] = values;
            }
        }
        var links = new Dictionary<RecordLink, IReadOnlySet<FormKey?>>();
        foreach (var link in Enum.GetValues<RecordLink>())
        {
            var values = records.Where(r => reader.HasLink(r.Record, link))
                .Select(r => EffectiveRecord.Of(r, edits[r.FormKey].Select(e => e.Edit)).Links.TryGetValue(link, out var set) ? set : r.Link(link))
                .ToHashSet();
            if (values.Count > 0)
            {
                links[link] = values;
            }
        }
        var flags = new Dictionary<RecordFlagKind, IReadOnlySet<bool>>();
        foreach (var flag in Enum.GetValues<RecordFlagKind>())
        {
            var states = records.Where(r => reader.Flag(r.Record, flag) is not null)
                .Select(r => EffectiveRecord.Of(r, edits[r.FormKey].Select(e => e.Edit)).Flags.TryGetValue(flag, out var on) ? on : r.Flag(flag)!.Value)
                .ToHashSet();
            if (states.Count > 0)
            {
                flags[flag] = states;
            }
        }
        var attachSlotted = records.Where(r => r.AttachParentSlots is not null)
            .Select(r => EffectiveRecord.Of(r, edits[r.FormKey].Select(e => e.Edit)).AttachParentSlots!).ToList();
        var modded = records.Where(r => r.ObjectModProperties is not null).ToList();
        var properties = modded.Select(r => EffectiveRecord.Of(r, edits[r.FormKey].Select(e => e.Edit)).ObjectModProperties!).ToList();
        var slotted = records.Where(r => r.BipedSlots is not null).Select(r => EffectiveRecord.Of(r, edits[r.FormKey].Select(e => e.Edit)).BipedSlots!).ToList();
        return new ManualState(
            records.Any(r => edits[r.FormKey].Any(e => e.Origin is ManualOrigin)),
            records.Any(r => Expressible(new Edit(r.FormKey, new SetName("Name")), r, writers)),
            records.Select(r => edits[r.FormKey].Select(e => e.Edit.Change).OfType<SetName>().LastOrDefault()?.Name ?? r.Name).ToHashSet(),
            records.Select(r => Tag(r.FormKey, NameTagPosition.Prefix)).ToHashSet(),
            records.Select(r => Tag(r.FormKey, NameTagPosition.Suffix)).ToHashSet(),
            fields,
            links,
            flags,
            [.. BipedSlotNames.For(release).Select(n => new SlotHolding(n.Key, n.Value, slotted.Count(s => s.Contains(n.Key))))],
            slotted.Count,
            attachSlotted.SelectMany(s => s).GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count()),
            attachSlotted.Count,
            properties.SelectMany(p => p.Distinct()).GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count()),
            properties.Count,
            [.. modded.SelectMany(r => ObjectModPropertyIds.Names(r.RecordType)).Distinct().Order(StringComparer.OrdinalIgnoreCase)]);
    }

    /// <summary>Gives the records a name in place of their manual one; null takes the manual one back.</summary>
    public static ManualEditStep SetName(IReadOnlyList<IRecordContext> records, ReplayResult replay, string? name, IReadOnlyList<IWriter> writers) =>
        Replace(records, replay, e => e.Change is SetName, r => name is null ? null : new Edit(r.FormKey, new SetName(name)), writers);

    /// <summary>Gives the records a tag on one side of the name in place of their manual one; null takes the manual one back.</summary>
    public static ManualEditStep SetTag(
        IReadOnlyList<IRecordContext> records, ReplayResult replay, NameTagPosition position, string? text, IReadOnlyList<IWriter> writers) =>
        Replace(records, replay, e => e.Change is AddNameTag tag && tag.Position == position, r => text is null ? null : new Edit(r.FormKey, new AddNameTag(position, text)), writers);

    /// <summary>Sets a field on the records in place of their manual value; null takes the manual value back.</summary>
    public static ManualEditStep SetField(
        IReadOnlyList<IRecordContext> records, ReplayResult replay, RecordField field, double? value, IReadOnlyList<IWriter> writers) =>
        Replace(records, replay, e => e.Change is SetField set && set.Field == field, r => value is { } v ? new Edit(r.FormKey, new SetField(field, v)) : null, writers);

    /// <summary>Sets a link on the records in place of their manual one; a null form empties it.</summary>
    public static ManualEditStep SetLink(IReadOnlyList<IRecordContext> records, ReplayResult replay, RecordLink link, FormKey? value, IReadOnlyList<IWriter> writers) =>
        Replace(records, replay, e => e.Change is SetLink set && set.Link == link, r => new Edit(r.FormKey, new SetLink(link, value)), writers);

    /// <summary>
    /// Takes a Fallout 4 object mod property off the records carrying it and gives them another in its place, both or neither for each record.
    /// With no old property, adds to every mod whose type takes the name; with no new one, only takes off.
    /// </summary>
    public static ManualEditStep ChangeObjectModProperty(
        IReadOnlyList<IRecordContext> records, ReplayResult replay, ObjectModProperty? old, ObjectModProperty? added, IReadOnlyList<IWriter> writers)
    {
        var edits = replay.Edits.ToLookup(e => e.Edit.Target);
        static bool Touches(Edit e, ObjectModProperty? property) =>
            property is not null && ((e.Change is AddObjectModProperty a && a.Property == property) || (e.Change is RemoveObjectModProperty r && r.Property == property));
        var actions = new List<ProjectAction>();
        List<FormKey> skipped = [];
        foreach (var record in records.Where(r => r.ObjectModProperties is not null && (added is null || ObjectModPropertyIds.Id(r.RecordType, added.Name) is not null)))
        {
            var all = edits[record.FormKey].ToList();
            if (old is not null && !EffectiveRecord.Of(record, all.Select(e => e.Edit)).ObjectModProperties!.Contains(old))
            {
                continue;
            }
            var manual = all.Where(e => e.Origin is ManualOrigin && (Touches(e.Edit, old) || Touches(e.Edit, added))).ToList();
            // an Edit only where the record would otherwise not be as asked
            var without = EffectiveRecord.Of(record, all.Except(manual).Select(e => e.Edit)).ObjectModProperties!;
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
            actions.AddRange(TakeBack(manual));
            actions.AddRange(made.Select(e => new AddRule(e)));
        }
        return new ManualEditStep(actions, skipped);
    }

    /// <summary>Takes back the records' manual Edits of a link.</summary>
    public static ManualEditStep TakeBackLink(IReadOnlyList<IRecordContext> records, ReplayResult replay, RecordLink link, IReadOnlyList<IWriter> writers) =>
        Replace(records, replay, e => e.Change is SetLink set && set.Link == link, _ => null, writers);

    /// <summary>Turns a flag on or off on the records, in place of their manual change to it; records without the flag are left out.</summary>
    public static ManualEditStep SetRecordFlag(
        IReadOnlyList<IRecordContext> records, ReplayResult replay, RecordFlagKind flag, bool on, IReadOnlyList<IWriter> writers)
    {
        var edits = replay.Edits.ToLookup(e => e.Edit.Target);
        bool Same(Edit e) => e.Change is SetRecordFlag set && set.Flag == flag;
        // an Edit only where the record would otherwise not be as asked
        Edit? Make(IRecordContext record) =>
            EffectiveRecord.Of(record, edits[record.FormKey].Where(e => !(e.Origin is ManualOrigin && Same(e.Edit))).Select(e => e.Edit)).Flags.GetValueOrDefault(flag, record.Flag(flag)!.Value) == on
                ? null
                : new Edit(record.FormKey, new SetRecordFlag(flag, on));
        return Replace([.. records.Where(r => r.Flag(flag) is not null)], replay, Same, Make, writers);
    }

    /// <summary>Gives the records a biped slot or takes it off, in place of their manual change to it; records without slots are left out.</summary>
    public static ManualEditStep SetSlot(IReadOnlyList<IRecordContext> records, ReplayResult replay, int slot, bool held, IReadOnlyList<IWriter> writers)
    {
        var edits = replay.Edits.ToLookup(e => e.Edit.Target);
        bool Same(Edit e) => (e.Change is AddBipedSlot a && a.Slot == slot) || (e.Change is RemoveBipedSlot r && r.Slot == slot);
        // an Edit only where the record would otherwise not be as asked
        Edit? Make(IRecordContext record) =>
            EffectiveRecord.Of(record, edits[record.FormKey].Where(e => !(e.Origin is ManualOrigin && Same(e.Edit))).Select(e => e.Edit)).BipedSlots!.Contains(slot) == held
                ? null
                : new Edit(record.FormKey, held ? new AddBipedSlot(slot) : new RemoveBipedSlot(slot));
        return Replace([.. records.Where(r => r.BipedSlots is not null)], replay, Same, Make, writers);
    }

    /// <summary>Gives the records an attach parent slot or takes it off, in place of their manual change to it; records without slots are left out.</summary>
    public static ManualEditStep SetAttachParentSlot(IReadOnlyList<IRecordContext> records, ReplayResult replay, FormKey slot, bool held, IReadOnlyList<IWriter> writers)
    {
        var edits = replay.Edits.ToLookup(e => e.Edit.Target);
        bool Same(Edit e) => (e.Change is AddAttachParentSlot a && a.Slot == slot) || (e.Change is RemoveAttachParentSlot r && r.Slot == slot);
        // an Edit only where the record would otherwise not be as asked
        Edit? Make(IRecordContext record) =>
            EffectiveRecord.Of(record, edits[record.FormKey].Where(e => !(e.Origin is ManualOrigin && Same(e.Edit))).Select(e => e.Edit)).AttachParentSlots!.Contains(slot) == held
                ? null
                : new Edit(record.FormKey, held ? new AddAttachParentSlot(slot) : new RemoveAttachParentSlot(slot));
        return Replace([.. records.Where(r => r.AttachParentSlots is not null)], replay, Same, Make, writers);
    }

    /// <summary>Takes back every manual Edit on the records.</summary>
    public static IReadOnlyList<ProjectAction> Clear(ReplayResult replay, IReadOnlySet<FormKey> records) =>
        [.. TakeBack(replay.Edits.Where(e => records.Contains(e.Edit.Target)))];

    /// <summary>Takes back Edits made by hand: a rule of one record loses them, and goes once it has none; a rule over more records stays, for
    /// a newer one to override. Edits not made by hand are left be.</summary>
    public static IReadOnlyList<ProjectAction> TakeBack(IEnumerable<AppliedEdit> edits) => [.. TakeBackEach(edits)];

    private static IEnumerable<ProjectAction> TakeBackEach(IEnumerable<AppliedEdit> edits)
    {
        foreach (var made in edits.Where(e => e.Origin is ManualOrigin).GroupBy(e => ((ManualOrigin)e.Origin).Rule))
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
        IReadOnlyList<IRecordContext> records, ReplayResult replay, Func<Edit, bool> same, Func<IRecordContext, Edit?> make, IReadOnlyList<IWriter> writers)
    {
        var manual = replay.Edits.Where(e => same(e.Edit)).ToLookup(e => e.Edit.Target);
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
            actions.AddRange(TakeBack(manual[record.FormKey]));
            if (edit is not null)
            {
                actions.Add(new AddRule(edit));
            }
        }
        return new ManualEditStep(actions, skipped);
    }

    private static bool Expressible(Edit edit, IRecordContext record, IReadOnlyList<IWriter> writers) =>
        writers.Any(w => Untrusted.Try(() => w.CanExpress(edit, record) ? w : null) is not null);
}
