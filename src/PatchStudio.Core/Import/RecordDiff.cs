// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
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
        // fields the Edits above leave as the plugin has them, though they compare unequal
        var settled = new HashSet<string>(StringComparer.Ordinal);
        if (mutator.IsRecipe(after))
        {
            Ingredients(target, reader.Ingredients(before) ?? [], reader.Ingredients(after) ?? [], edited, mutator, edits);
            if (Conditions(target, reader.Conditions(before) ?? [], reader.Conditions(after) ?? [], after, edited, mutator, edits))
            {
                settled.Add("Conditions");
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
                .Where(f => f.Changed && left.Contains(f.Name) && !settled.Contains(f.Name) && !Listed.Contains(f.Name) && !Housekeeping.Matches(f))
                .Select(f => new CarriedChange(CarriedKind.Field, f.Name)),
            .. removed.Distinct().Select(k => new CarriedChange(k)),
        ];
        return edits;
    }

    // the paths of the changed values under a field, such as /[0]/Data/ParameterOneNumber
    private static IEnumerable<string> Leaves(InspectedField field, string at) =>
        field.Children.Count == 0 ? [at] : field.Children.Where(c => c.Changed).SelectMany(c => Leaves(c, $"{at}/{c.Name}"));

    // Mutagen reads a form parameter's raw FormID into the number beside it, which a condition made in memory leaves at 0
    private static bool NamesForm(string path, List<RecordCondition> conditions) =>
        path.Split('/') is [_, var at, "Data", "ParameterOneNumber"] && int.TryParse(at.Trim('[', ']'), CultureInfo.InvariantCulture, out var index)
        && index < conditions.Count && conditions[index].Parameter is not null;

    // each item's count, as one entry where the plugin has several
    private static void Ingredients(FormKey target, IReadOnlyList<RecordIngredient> had, IReadOnlyList<RecordIngredient> takes, IMajorRecord edited, IRecordMutator mutator, List<Edit> edits)
    {
        if (had.SequenceEqual(takes))
        {
            return;
        }
        var counts = takes.GroupBy(i => i.Item).Select(g => new RecordIngredient(g.Key, g.Sum(i => i.Count))).ToList();
        var were = had.GroupBy(i => i.Item).ToDictionary(g => g.Key, g => (Count: g.Sum(i => i.Count), Entries: g.Count()));
        edits.AddRange(were.Keys.Where(k => counts.All(c => c.Item != k)).Select(k => new Edit(target, new RemoveIngredient(k))));
        edits.AddRange(counts.Where(c => !were.TryGetValue(c.Item, out var was) || was.Count != c.Count || was.Entries > 1).Select(c => new Edit(target, new SetIngredient(c.Item, c.Count))));
        mutator.SetIngredients(edited, takes);
    }

    // removed where the plugin has fewer of one, added after the rest; left carried where that does not give the plugin's conditions exactly
    private static bool Conditions(
        FormKey target, IReadOnlyList<RecordCondition> had, IReadOnlyList<RecordCondition> has, IMajorRecordGetter after, IMajorRecord edited, IRecordMutator mutator, List<Edit> edits)
    {
        var wanted = has.Select(c => c.Unplaced()).ToList();
        if (had.Select(c => c.Unplaced()).SequenceEqual(wanted))
        {
            return false;
        }
        var gone = had.Select(c => c.Unplaced()).Distinct().Where(c => had.Count(h => h.Unplaced() == c) > wanted.Count(w => w == c)).ToList();
        var kept = had.Where(h => !gone.Contains(h.Unplaced())).ToList();
        var left = kept.Select(k => k.Unplaced()).ToList();
        var added = new List<RecordCondition>();
        foreach (var condition in wanted)
        {
            if (!left.Remove(condition))
            {
                added.Add(condition);
            }
        }
        if (!kept.Select(k => k.Unplaced()).Concat(added).SequenceEqual(wanted) || !added.All(mutator.CanWrite))
        {
            return false;
        }
        mutator.SetConditions(edited, [.. kept, .. added]);
        if (RecordInspection.Compare([RecordFields.Read(edited), RecordFields.Read(after)]).FirstOrDefault(f => f.Name == "Conditions") is { Changed: true } differs
            && Leaves(differs, "").Any(path => !NamesForm(path, wanted)))
        {
            mutator.SetConditions(edited, had);
            return false;
        }
        edits.AddRange(gone.Select(c => new Edit(target, new RemoveCondition(c))));
        edits.AddRange(added.Select(c => new Edit(target, new AddCondition(c))));
        return true;
    }
}