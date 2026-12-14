// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Games;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Inspection.Filters;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Import;

/// <summary>What one plugin's override of a record changes from the version before it, as Edits.</summary>
internal static class RecordDiff
{
    // lists compared by position here that Edits treat as sets, whose changes the kinds below report
    private static readonly HashSet<string> Listed = ["Keywords", "Entries", "Items"];

    private static readonly HousekeepingFilter Housekeeping = new();

    /// <param name="before">The version the plugin overrides.</param>
    /// <param name="after">The plugin's version.</param>
    /// <param name="reader">Reads fields and lists.</param>
    /// <param name="mutator">Says what a plugin can write, which is what is brought in as Edits.</param>
    /// <param name="carried">What changed that no Edit kind covers.</param>
    public static IReadOnlyList<Edit> Of(IMajorRecordGetter before, IMajorRecordGetter after, IRecordReader reader, IRecordMutator mutator, out IReadOnlyList<CarriedChange> carried)
    {
        var target = after.FormKey;
        var edits = new List<Edit>();
        // the version before as the Edits leave it; what still differs from the plugin's is carried
        var edited = (IMajorRecord)before.DeepCopy();
        var was = RecordKeywords.Of(before) ?? new HashSet<FormKey>();
        var now = RecordKeywords.Of(after) ?? new HashSet<FormKey>();
        edits.AddRange(now.Except(was).Select(k => new Edit(target, new AddKeyword(new KeywordForm(k)))));
        edits.AddRange(was.Except(now).Select(k => new Edit(target, new RemoveKeyword(new KeywordForm(k)))));
        if (reader.Name(after) is { } name && name != reader.Name(before) && mutator.CanName(edited))
        {
            edits.Add(new Edit(target, new SetName(name)));
            mutator.SetName(edited, name);
        }
        if (mutator.HasDescription(after) && reader.Trait(after, RecordTrait.Description) is { } description && description != reader.Trait(before, RecordTrait.Description))
        {
            edits.Add(new Edit(target, new SetDescription(description)));
            mutator.SetDescription(edited, description);
        }
        if (BipedSlotMask.Of(before) is { } slotsWere && BipedSlotMask.Of(after) is { } slots && !slots.SetEquals(slotsWere)
            && KnownGames.Of(after).Armor.IsInstanceOfType(after))
        {
            edits.AddRange(slots.Except(slotsWere).Order().Select(s => new Edit(target, new AddBipedSlot(s))));
            edits.AddRange(slotsWere.Except(slots).Order().Select(s => new Edit(target, new RemoveBipedSlot(s))));
            mutator.SetBipedSlots(edited, BipedSlotFlags.Of(slots));
        }
        foreach (var field in Enum.GetValues<RecordField>().Where(f => mutator.CanSet(after, f)))
        {
            if (reader.Get(after, field) is { } value && value != reader.Get(before, field))
            {
                edits.Add(new Edit(target, new SetField(field, value)));
                mutator.Set(edited, field, value);
            }
        }
        foreach (var link in Enum.GetValues<RecordLink>().Where(l => mutator.CanSetLink(after, l)))
        {
            if (reader.Link(after, link) is var form && form != reader.Link(before, link))
            {
                edits.Add(new Edit(target, new SetLink(link, form)));
                mutator.SetLink(edited, link, form);
            }
        }
        foreach (var flag in Enum.GetValues<RecordFlagKind>().Where(f => mutator.CanSetFlag(after, f)))
        {
            if (reader.Flag(after, flag) is { } on && on != reader.Flag(edited, flag))
            {
                edits.Add(new Edit(target, new SetRecordFlag(flag, on)));
                mutator.SetFlag(edited, flag, on);
            }
        }
        var removed = new List<CarriedKind>();
        var entries = reader.Contents(before).ToList();
        var added = new List<(FormKey Item, short Level, short Count)>();
        foreach (var entry in reader.Contents(after))
        {
            if (!entries.Remove(entry))
            {
                added.Add(entry);
            }
        }
        foreach (var (item, level, count) in added)
        {
            var changed = entries.FindIndex(e => e.Item == item);
            if (changed >= 0)
            {
                entries.RemoveAt(changed);
                removed.Add(CarriedKind.ChangedEntries);
            }
            else
            {
                edits.Add(new Edit(target, new DistributeItem(item, level, count)));
            }
        }
        if (entries.Count > 0)
        {
            removed.Add(CarriedKind.RemovedEntries);
        }
        var forms = reader.FormListItems(before).ToList();
        var listed = reader.FormListItems(after).ToList();
        var gone = listed.Aggregate(forms.ToList(), (left, form) =>
        {
            left.Remove(form);
            return left;
        });
        // a removal takes every occurrence, so one leaving a repeated form in the list is carried
        edits.AddRange(gone.Distinct().Where(f => !listed.Contains(f)).Select(f => new Edit(target, new RemoveFromFormList(f))));
        foreach (var form in listed)
        {
            if (!forms.Remove(form))
            {
                edits.Add(new Edit(target, new AddToFormList(form)));
            }
        }
        if (gone.Any(listed.Contains))
        {
            removed.Add(CarriedKind.RemovedFormListEntries);
        }
        var read = RecordFields.Read(after);
        var left = RecordInspection.Compare([RecordFields.Read(edited), read]).Where(f => f.Changed).Select(f => f.Name).ToHashSet();
        carried =
        [
            .. RecordInspection.Compare([RecordFields.Read(before), read])
                .Where(f => f.Changed && left.Contains(f.Name) && !Listed.Contains(f.Name) && !Housekeeping.Matches(f))
                .Select(f => new CarriedChange(CarriedKind.Field, f.Name)),
            .. removed.Distinct().Select(k => new CarriedChange(k)),
        ];
        return edits;
    }
}
