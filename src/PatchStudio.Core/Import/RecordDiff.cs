// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Inspection.Filters;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Import;

/// <summary>What one plugin's override of a record changes from the version before it, as Edits.</summary>
internal static class RecordDiff
{
    // fields the Edits below cover, by Mutagen's names, and bookkeeping that is no change of meaning
    private static readonly HashSet<string> Covered =
        ["Keywords", "Name", "Weight", "Value", "ArmorRating", "Damage", "BaseDamage", "BasicStats", "Entries", "Items"];

    private static readonly HousekeepingFilter Housekeeping = new();

    /// <param name="before">The version the plugin overrides.</param>
    /// <param name="after">The plugin's version.</param>
    /// <param name="reader">Reads fields and lists.</param>
    /// <param name="carried">What changed that no Edit kind covers.</param>
    public static IReadOnlyList<Edit> Of(IMajorRecordGetter before, IMajorRecordGetter after, IRecordReader reader, out IReadOnlyList<CarriedChange> carried)
    {
        var target = after.FormKey;
        var edits = new List<Edit>();
        var was = RecordKeywords.Of(before) ?? new HashSet<FormKey>();
        var now = RecordKeywords.Of(after) ?? new HashSet<FormKey>();
        edits.AddRange(now.Except(was).Select(k => new Edit(target, new AddKeyword(new KeywordForm(k)))));
        edits.AddRange(was.Except(now).Select(k => new Edit(target, new RemoveKeyword(new KeywordForm(k)))));
        if (after is INamedGetter { Name: { } name } && name != (before as INamedGetter)?.Name)
        {
            edits.Add(new Edit(target, new SetName(name)));
        }
        var slotsOnly = false;
        if (BipedSlotMask.Of(before) is { } slotsWere && BipedSlotMask.Of(after) is { } slots && after is Mutagen.Bethesda.Skyrim.IArmorGetter or Mutagen.Bethesda.Fallout4.IArmorGetter)
        {
            edits.AddRange(slots.Except(slotsWere).Order().Select(s => new Edit(target, new AddBipedSlot(s))));
            edits.AddRange(slotsWere.Except(slots).Order().Select(s => new Edit(target, new RemoveBipedSlot(s))));
            slotsOnly = BipedSlotMask.OnlySlotsDiffer(before, after);
        }
        foreach (var field in Enum.GetValues<RecordField>())
        {
            if (reader.Get(after, field) is { } value && reader.Get(before, field) is { } old && value != old)
            {
                edits.Add(new Edit(target, new SetField(field, value)));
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
        foreach (var form in reader.FormListItems(after))
        {
            if (!forms.Remove(form))
            {
                edits.Add(new Edit(target, new AddToFormList(form)));
            }
        }
        if (forms.Count > 0)
        {
            removed.Add(CarriedKind.RemovedFormListEntries);
        }
        carried =
        [
            .. RecordInspection.Compare([RecordFields.Read(before), RecordFields.Read(after)])
                .Where(f => f.Changed && !Covered.Contains(f.Name) && !(slotsOnly && f.Name is "BodyTemplate" or "BipedBodyTemplate") && !Housekeeping.Matches(f))
                .Select(f => new CarriedChange(CarriedKind.Field, f.Name)),
            .. removed.Distinct().Select(k => new CarriedChange(k)),
        ];
        return edits;
    }
}
