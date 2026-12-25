// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kit;

/// <summary>Writes Edits as one rule line per record, filtered to it by form, and rules over keywords as one line each, in their type's folder under their group.</summary>
public sealed class RuleLineWriter(WriterInfo info, RuleFormat format, IModlistContext modlist) : IWriter
{
    public const string Separators = ",~=";

    public WriterInfo Info => info;

    public bool CanExpress(Edit edit, IRecordContext target) => format.Types.GetValueOrDefault(target.RecordType) is { } type && type.Reaches?.Invoke(target) != false && Writable(edit.Change, target) && edit.Change switch
    {
        AddKeyword add => type.AddsKeywords && FormRefs.Resolve(modlist, add.Keyword) is not null,
        RemoveKeyword remove => type.RemovesKeywords && FormRefs.Resolve(modlist, remove.Keyword) is not null,
        SetName set => type.Names && format.Nameable(set.Name) && (target.Name is null || format.Nameable(target.Name)),
        AddNameTag tag => type.Names && format.Nameable(tag.Text) && (target.Name is null || format.Nameable(target.Name)),
        SetField field => type.Fields?.ContainsKey(field.Field) ?? false,
        DistributeItem item => Distribution(type, item) is not null,
        AddToFormList or RemoveFromFormList => type.FormList,
        AddBipedSlot or RemoveBipedSlot => type.BipedSlots,
        SetLink link => type.Links?.GetValueOrDefault(link.Link) is { } key && (link.Value is { } form
            ? modlist.IsActive(form.ModKey) && (key.Accepts is null || key.Accepts.Any(t => modlist.IsRecordType(form, t) == true))
            : key.Empties),
        SetRecordFlag flag => (type.Flags?.Names.ContainsKey(flag.Flag) ?? false) || (flag.On && (type.FlagSwitches?.ContainsKey(flag.Flag) ?? false)),
        AddAttachParentSlot add => type.AttachParentSlots && modlist.IsActive(add.Slot.ModKey),
        RemoveAttachParentSlot => type.AttachParentSlots,
        AddEntry add => modlist.IsActive(add.Form.ModKey) && EntryKey(type, add.List, add.Form) is not null
            && (type.Entries![add.List].Rank is not { } rank || add.Rank == 0 || add.Rank == rank),
        RemoveEntry remove => EntryKey(type, remove.List, remove.Form)?.Remove is not null,
        AddObjectModProperty add => type.Properties?.AddEntry(modlist, target, add.Property) is not null && (add.Property.Form is not { } added || modlist.IsActive(added.ModKey)),
        RemoveObjectModProperty remove => type.Properties?.Remove(modlist, target, remove.Property) is not null,
        DropObjectModProperties drop => type.Properties is { } properties && (!target.Keywords.Any(k => drop.DropsKeyword(new KeywordForm(k))) || type.RemovesKeywords)
            && (target.ObjectModProperties ?? []).Where(drop.Drops).All(p => properties.Remove(modlist, target, p) is not null),
        _ => false,
    };

    private bool Writable(Change change, IRecordContext target) => Named(change, target).Prepend(target.FormKey).All(f => FormRefs.Writable(f, Separators));

    // the forms its line would name; a property's is its format's to check
    private IEnumerable<FormKey> Named(Change change, IRecordContext target) => change switch
    {
        AddKeyword { Keyword: var keyword } => Resolved(keyword),
        RemoveKeyword { Keyword: var keyword } => Resolved(keyword),
        DistributeItem { Item: var item } => [item],
        AddToFormList { Item: var item } => [item],
        RemoveFromFormList { Item: var item } => [item],
        SetLink { Value: { } value } => [value],
        AddAttachParentSlot { Slot: var slot } => [slot],
        RemoveAttachParentSlot { Slot: var slot } => [slot],
        AddEntry { Form: var form } => [form],
        RemoveEntry { Form: var form } => [form],
        DropObjectModProperties drop => target.Keywords.Where(k => drop.DropsKeyword(new KeywordForm(k))),
        _ => [],
    };

    private IEnumerable<FormKey> Resolved(KeywordRef keyword) => FormRefs.Resolve(modlist, keyword) is { } form ? [form] : [];

    // as the patcher's own reading of the line finds it
    public RuleFilter? AsRead(WrittenRule rule) => CanWrite(rule) ? format.ReadFilter(rule.RecordType, RuleLine(format.Types[rule.RecordType], rule), modlist) : null;

    private bool CanWrite(WrittenRule rule) =>
        format.Types.GetValueOrDefault(rule.RecordType) is { KeywordFilters: true } type
        && LineFilter.Of(rule.Filter, rule.RecordType) is { Ranges.Count: 0 } filter
        && (filter.Slots.Count == 0 || (type.SlotKey is not null && !(type.SlotKeyIsGroup && filter.All.Count + filter.Any.Count > 0)))
        && rule.Changes.Count > 0 && rule.Changes.All(change => change switch
        {
            AddKeyword add => type.AddsKeywords && FormRefs.Resolve(modlist, add.Keyword) is { } added && FormRefs.Writable(added, Separators),
            RemoveKeyword remove => type.RemovesKeywords && FormRefs.Resolve(modlist, remove.Keyword) is { } removed && FormRefs.Writable(removed, Separators),
            SetField field => type.Fields?.ContainsKey(field.Field) ?? false,
            _ => false,
        });

    // the keys for a form of a list, by the form's type
    private (string Add, string? Remove)? EntryKey(RuleType type, RecordList list, FormKey form) =>
        type.Entries?.GetValueOrDefault(list) is { } keys && keys.ByType.FirstOrDefault(k => modlist.IsRecordType(form, k.Key) == true) is { Key: not null } found
            ? found.Value
            : null;

    public WriteResult Write(WriteRequest request)
    {
        var group = request.Name;
        var problems = new List<Problem>();
        var paths = new SortedDictionary<string, (RuleType Type, List<string> Lines)>(StringComparer.Ordinal);
        void Add(RuleType type, string file, string line)
        {
            var path = $"{format.Root}/{type.Folder}/{group}/{file}.ini";
            if (!paths.TryGetValue(path, out var lines))
            {
                paths[path] = lines = (type, []);
            }
            lines.Lines.Add(line);
        }
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            if (!request.Records.TryGetValue(edits.Key, out var target) || format.Types.GetValueOrDefault(target.RecordType) is not { } type)
            {
                problems.Add(new NotWritable(edits.Key));
                continue;
            }
            // named for the plugin defining the record, so the patcher skips it while that plugin is not loaded
            Add(type, edits.Key.ModKey.FileName, Line(type, target, [.. edits]));
        }
        foreach (var rule in request.Rules ?? [])
        {
            Add(format.Types[rule.RecordType], "Rules", RuleLine(format.Types[rule.RecordType], rule));
        }

        var settings = IniValues.Open(modlist, format.Settings);
        var files = new List<string>();
        foreach (var (path, (type, lines)) in paths)
        {
            var folder = type.Folder;
            request.Output.WriteLines(path, [$"{format.Comment} {WrittenConfigs.Header}", .. lines]);
            files.Add(path);
            if (!RuleFormat.Enabled(settings, type.Switch))
            {
                problems.Add(new PatcherText(Strings.FormatWriterSwitchOff(folder, type.Switch, format.Settings, info.DisplayName)));
            }
            if (type.Feature is { } feature && !RuleFormat.Enabled(settings, feature, "Features"))
            {
                problems.Add(new PatcherText(Strings.FormatWriterFeatureOff(folder, feature, format.Settings, info.DisplayName)));
            }
        }
        return new WriteResult(files, problems);
    }

    // the keyword filters, then the changes, the last of each field's
    private string RuleLine(RuleType type, WrittenRule rule)
    {
        var filter = LineFilter.Of(rule.Filter, rule.RecordType)!;
        var parts = new List<string>();
        AddList(parts, "filterByKeywords", filter.All.Select(FormRefs.Pipe));
        AddList(parts, "filterByKeywordsOr", filter.Any.Select(FormRefs.Pipe));
        AddList(parts, "filterByKeywordsExcluded", filter.None.Select(FormRefs.Pipe));
        if (type.SlotKey is { } slotKey)
        {
            AddList(parts, slotKey, filter.Slots.Select(RuleSlots.Write));
        }
        AddList(parts, "filterByModNames", filter.Plugins);
        var keywordKeys = type.KeywordKeys ?? KeywordKeys.Default;
        AddList(parts, keywordKeys.Add, rule.Changes.OfType<AddKeyword>()
            .Select(a => string.Format(CultureInfo.InvariantCulture, keywordKeys.AddEntry, FormRefs.Pipe(FormRefs.Resolve(modlist, a.Keyword)!.Value))));
        AddList(parts, keywordKeys.Remove, rule.Changes.OfType<RemoveKeyword>().Select(r => FormRefs.Pipe(FormRefs.Resolve(modlist, r.Keyword)!.Value)));
        foreach (var field in rule.Changes.OfType<SetField>().GroupBy(f => f.Field))
        {
            parts.Add(type.Setting(field.Key, field.Last().Value));
        }
        return string.Join(':', parts);
    }

    // filter first, the name last: every other value runs to the next ':'
    private string Line(RuleType type, IRecordContext target, IReadOnlyList<Edit> edits)
    {
        var effective = EffectiveContext.Of(target, edits, modlist);
        var keywords = effective.KeywordRefs.Select(k => FormRefs.Resolve(modlist, k)).OfType<FormKey>().ToHashSet();
        var parts = new List<string> { $"{type.Filter}={FormRefs.Pipe(target.FormKey)}" };
        var keywordKeys = type.KeywordKeys ?? KeywordKeys.Default;
        AddList(parts, keywordKeys.Add, keywords.Where(k => !target.Keywords.Contains(k)).Select(k => string.Format(CultureInfo.InvariantCulture, keywordKeys.AddEntry, FormRefs.Pipe(k))));
        var removed = edits.Select(e => e.Change).OfType<RemoveKeyword>().Select(r => FormRefs.Resolve(modlist, r.Keyword)).OfType<FormKey>();
        AddList(parts, keywordKeys.Remove, target.Keywords.Concat(removed).Distinct().Where(k => !keywords.Contains(k)).Select(FormRefs.Pipe));
        var slots = target.BipedSlots ?? new HashSet<int>();
        var wanted = effective.BipedSlots ?? slots;
        AddList(parts, "bipedSlotsToAdd", wanted.Except(slots).Order().Select(RuleSlots.Write));
        AddList(parts, "bipedSlotsToRemove", slots.Except(wanted).Order().Select(RuleSlots.Write));
        foreach (var (field, value) in effective.ChangedFields)
        {
            parts.Add(type.Setting(field, value));
        }
        foreach (var (link, value) in effective.ChangedLinks)
        {
            parts.Add($"{type.Links![link].Key}={(value is { } form ? FormRefs.Pipe(form) : "null")}");
        }
        if (target.AttachParentSlots is { } attachSlots && effective.AttachParentSlots is { } wantedAttachSlots)
        {
            AddList(parts, "attachParentSlotKeywordsToAdd", wantedAttachSlots.Except(attachSlots).Select(FormRefs.Pipe));
            AddList(parts, "attachParentSlotKeywordsToRemove", attachSlots.Except(wantedAttachSlots).Select(FormRefs.Pipe));
        }
        foreach (var list in effective.ChangedLists)
        {
            var wantedEntries = effective.Entries(list)!;
            var before = target.Entries(list) ?? new HashSet<FormKey>();
            var ranks = edits.Select(e => e.Change).OfType<AddEntry>().Where(a => a.List == list).GroupBy(a => a.Form).ToDictionary(g => g.Key, g => g.Last().Rank);
            var ranked = type.Entries![list].Ranked;
            foreach (var group in wantedEntries.Except(before).GroupBy(f => EntryKey(type, list, f)!.Value.Add, StringComparer.Ordinal))
            {
                AddList(parts, group.Key, group.Select(f => ranked ? string.Create(CultureInfo.InvariantCulture, $"{FormRefs.Pipe(f)}={ranks.GetValueOrDefault(f)}") : FormRefs.Pipe(f)));
            }
            foreach (var group in before.Except(wantedEntries).GroupBy(f => EntryKey(type, list, f)!.Value.Remove!, StringComparer.Ordinal))
            {
                AddList(parts, group.Key, group.Select(FormRefs.Pipe));
            }
        }
        foreach (var (flag, on) in effective.ChangedFlags.Where(f => f.Value && (type.FlagSwitches?.ContainsKey(f.Key) ?? false)))
        {
            parts.Add($"{type.FlagSwitches![flag]}=true");
        }
        if (type.Flags is { } flags)
        {
            AddList(parts, flags.Set, effective.ChangedFlags.Where(f => f.Value).Select(f => flags.Names[f.Key]));
            AddList(parts, flags.Remove, effective.ChangedFlags.Where(f => !f.Value).Select(f => flags.Names[f.Key]));
        }
        foreach (var key in edits.Select(e => e.Change).OfType<DistributeItem>().Select(i => Distribution(type, i)!.Value).GroupBy(d => d.Key, StringComparer.Ordinal))
        {
            AddList(parts, key.Key, key.Select(d => d.Entry));
        }
        AddList(parts, "formsToRemove", edits.Select(e => e.Change).OfType<RemoveFromFormList>().Select(r => FormRefs.Pipe(r.Item)));
        AddList(parts, "formsToAdd", edits.Select(e => e.Change).OfType<AddToFormList>().Select(a => FormRefs.Pipe(a.Item)));
        if (type.Properties is { } properties && target.ObjectModProperties is { } propertiesBefore && effective.ObjectModProperties is { } propertiesAfter)
        {
            var kept = propertiesAfter.ToList();
            foreach (var gone in propertiesBefore.Where(p => !kept.Remove(p)))
            {
                var (key, entry) = properties.Remove(modlist, target, gone)!.Value;
                AddList(parts, key, [entry]);
            }
            var had = propertiesBefore.ToList();
            AddList(parts, properties.Add, propertiesAfter.Where(p => !had.Remove(p)).Select(p => properties.AddEntry(modlist, target, p)!));
        }
        if (edits.Any(e => e.Change is SetName or AddNameTag) && effective.Name is { } name)
        {
            parts.Add($"fullName=~{name}~");
        }
        return string.Join(':', parts);
    }

    // the key and entry giving the item; null where the type takes none or not as given
    private (string Key, string Entry)? Distribution(RuleType type, DistributeItem item) => type.Distribution switch
    {
        // RobCo and SkyPatcher skip an entry with a negative level or count, and SkyPatcher a container's count of 0
        // (object_leveledLists.cpp:976-983, 1026; leveledlist.cpp:489-503; container.cpp:47-55)
        RuleDistribution.LeveledList when item.Level < 0 || item.Count is < 0 or > short.MaxValue => null,
        RuleDistribution.Container when item.Count < 1 => null,
        RuleDistribution.LeveledList => format.LeveledListEntry(item),
        _ when item.Once || item.ChanceNone != 0 => null,
        RuleDistribution.Container => ("addToContainers", string.Create(CultureInfo.InvariantCulture, $"{FormRefs.Pipe(item.Item)}~{item.Count}")),
        RuleDistribution.Npc => ("objectsToAdd", string.Create(CultureInfo.InvariantCulture, $"{FormRefs.Pipe(item.Item)}={item.Count}")),
        RuleDistribution.FormsToAdd => ("formsToAdd", FormRefs.Pipe(item.Item)),
        _ => null,
    };

    // a key the patcher reads once per line: values for one already on the line join its list
    private static void AddList(List<string> parts, string key, IEnumerable<string> values)
    {
        var list = values.ToList();
        if (list.Count == 0)
        {
            return;
        }
        var at = parts.FindIndex(p => p.StartsWith(key + "=", StringComparison.Ordinal));
        if (at >= 0)
        {
            parts[at] = $"{parts[at]},{string.Join(',', list)}";
        }
        else
        {
            parts.Add($"{key}={string.Join(',', list)}");
        }
    }
}
