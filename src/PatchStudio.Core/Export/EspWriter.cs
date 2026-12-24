// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Loqui;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Export;

/// <summary>Writes Edits as overrides in a plugin of their own.</summary>
/// <param name="release">The game the plugin is for.</param>
/// <param name="loadOrder">Orders the plugin's masters.</param>
/// <param name="language">The language names are written in.</param>
/// <param name="resolve">Finds records' winning versions, for the armor addons that follow an armor's biped slots; null leaves addons alone.</param>
/// <param name="open">Opens a plugin, for records that sit inside others such as cells; null leaves those unwritten.</param>
/// <param name="ids">Where the project's own forms stand; null gives each the lowest free ID.</param>
/// <param name="layout">How the records are laid out over plugins; null for one full plugin.</param>
/// <param name="project">The ID stamped into each plugin's header as <see cref="ProjectStamp"/> words it; null stamps nothing.</param>
/// <param name="stored">The stored record a carried field of a record is copied from, by the record and the change carrying it.</param>
public sealed class EspWriter(
    GameRelease release,
    PluginLoadOrder loadOrder,
    Language language,
    Func<IReadOnlyCollection<FormKey>, IReadOnlyDictionary<FormKey, ResolvedRecord>>? resolve = null,
    Func<ModKey, IModDisposeGetter>? open = null,
    PluginIds? ids = null,
    PluginLayout? layout = null,
    Func<Guid>? project = null,
    Func<FormKey, CarryField, IMajorRecordGetter?>? stored = null)
    : IPlacingWriter
{
    public const string Id = "esp";

    private readonly IRecordMutator _mutator = RecordMutators.For(release);
    private readonly PluginLayout _layout = layout ?? PluginLayout.One;
    private readonly Lazy<Dictionary<ModKey, int>> _loadIndex = new(() => loadOrder.Active.Select((p, i) => (p.ModKey, i)).DistinctBy(p => p.ModKey).ToDictionary());

    public WriterInfo Info { get; } = new(Id, Id, CreatesRecords: true);

    public bool CanExpress(Edit edit, IRecordContext target) => RecordPatcher.CanCarry(_mutator, edit, target);

    /// <summary>The same writer, laying its records out as given.</summary>
    public EspWriter Laid(PluginLayout laid) => new(release, loadOrder, language, resolve, open, ids, laid, project, stored);

    public WriteResult Write(WriteRequest request) => Place(request).Result;

    public (WriteResult Result, IdRegistry Placed) Place(WriteRequest request)
    {
        var built = Build(request);
        var (parts, released) = Parts(built, KeyOf(request.Name));
        var order = new MastersListOrderingByLoadOrder(loadOrder.Active.Select(p => p.ModKey).Concat(parts.Select(p => p.ModKey)).Distinct());
        foreach (var part in parts)
        {
            using var written = new MemoryStream();
            part.WriteToBinary(written, new BinaryWriteParameters
            {
                MastersListContent = MastersListContentOption.NoCheck,
                MastersListOrdering = order,
                TargetLanguageOverride = language,
                MinimumFormID = ids?.LowerRange() is { } lower ? new ForceLowerFormIdRangeOption { ForceLowerRangeSetting = lower } : new AutomaticLowerFormIdRangeOption(),
                LowerRangeDisallowedHandler = new AddPlaceholderMasterIfLowerRangeDisallowed { ModKey = loadOrder.Active.FirstOrDefault()?.ModKey },
            });
            request.Output.Write(part.ModKey.FileName, written.ToArray());
        }
        return (new WriteResult([.. parts.Select(p => p.ModKey.FileName.String)], built.Problems), released);
    }

    /// <summary>The request's Edits as one plugin in memory under <see cref="ProjectRecords.Plugin"/>, the project's own records at their own FormKeys.</summary>
    public PluginBelow InMemory(WriteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var built = Build(request with { Name = Path.GetFileNameWithoutExtension(ProjectRecords.Plugin.FileName.String) });
        return new PluginBelow(built.Patch, built.Defined.ToDictionary(d => d.Value, d => d.Key));
    }

    /// <summary>What the plugins written from the request would need, for choosing how to lay them out.</summary>
    public PluginShape Shape(WriteRequest request)
    {
        var built = Build(request);
        var keyOf = KeyOf(request.Name);
        var light = LightRange(built.Patch);
        var records = Weigh(built, _mutator.Records(built.Patch));
        var split = Lay(built, records, keyOf, new PluginLayout(Split: true));
        List<ModKey> masters = [.. Masters(built.Patch, built.Winners.Values)];
        return new PluginShape(masters.Count, split.Parts.Count, records.Count(r => r.Created), light is { } high ? (int)(high - Low() + 1) : 0)
        {
            Missing = [.. masters.Where(m => !_loadIndex.Value.ContainsKey(m))],
        };
    }

    // created: the key in the patch of each record the project creates, by its placeholder; defined: the key of each keyword it defines, by editor ID
    private sealed record Built(
        IMod Patch, Dictionary<FormKey, ModKey> Winners, List<Problem> Problems, Dictionary<FormKey, FormKey> Created, IReadOnlyDictionary<string, FormKey> Defined);

    // every Edit in one plugin, with the plugin whose version each override overrides
    private Built Build(WriteRequest request)
    {
        var patch = ModFactory.Activator(KeyOf(request.Name)(0), release);
        // created records keep their project IDs, so records the export defines start past them
        patch.NextFormID = request.Records.Keys.Where(k => k.ModKey == ProjectRecords.Plugin).Select(k => k.ID + 1).Append(patch.NextFormID).Max();
        var defined = new Dictionary<string, FormKey>(StringComparer.OrdinalIgnoreCase);
        var patcher = new RecordPatcher(_mutator, new KeywordResolver(request.Modlist, editorId => defined[editorId] = _mutator.DefineKeyword(patch, editorId, null)), request.Modlist, stored);
        var problems = new List<Problem>();
        var winners = new Dictionary<FormKey, ModKey>();
        var addons = new Dictionary<FormKey, IMajorRecord>();
        // each record the project created, with the FormKey it takes in this plugin
        var created = new Dictionary<FormKey, FormKey>();
        using var nested = open is null ? null : new NestedOverrides(_mutator, patch, open);
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            if (!request.Records.TryGetValue(edits.Key, out var target))
            {
                problems.Add(new RecordNotFound(edits.Key));
                continue;
            }
            if (target.Plugin == ProjectRecords.Plugin)
            {
                Create(patch, target, patcher.Patch(target, [.. edits]), created, problems);
                continue;
            }
            if (patch.TryGetTopLevelGroup(target.Record.GetType()) is { } group)
            {
                group.AddUntyped(patcher.Patch(target, [.. edits]));
            }
            else if (nested is not null)
            {
                var getter = LoquiRegistration.GetRegister(target.Record.GetType()).GetterType;
                patcher.Apply(nested.Of(target.Plugin, target.FormKey, getter), target, [.. edits]);
            }
            else
            {
                problems.Add(new CannotOverride(edits.Key, target.RecordType));
                continue;
            }
            winners[target.FormKey] = target.Plugin;
            Follow(patcher, target, [.. edits], patch, addons, winners);
        }
        foreach (var target in request.Records.Values.Where(r => r.Plugin == ProjectRecords.Plugin && !created.ContainsKey(r.FormKey)).ToList())
        {
            Create(patch, target, patcher.Patch(target, []), created, problems);
        }
        // a created record a written one links to that the request lacks cannot be written
        HashSet<FormKey> unwritten = [.. Links(patch).Where(k => k.ModKey == ProjectRecords.Plugin && !created.ContainsKey(k))];
        problems.AddRange(unwritten.Select(k => new LinkCleared(k)));
        patch.RemapLinks(created.Concat(unwritten.Select(k => KeyValuePair.Create(k, FormKey.Null))).ToDictionary());
        return new Built(patch, winners, problems, created, InEditorIdOrder(patch, defined));
    }

    // the keywords the export defines, each moved to the place its editor ID takes among theirs in ordinal order, whatever order the Edits named them in
    private static Dictionary<string, FormKey> InEditorIdOrder(IMod patch, Dictionary<string, FormKey> defined)
    {
        List<string> names = [.. defined.Keys.Order(StringComparer.Ordinal)];
        List<FormKey> places = [.. defined.Values.OrderBy(k => k.ID)];
        var moved = new Dictionary<FormKey, FormKey>();
        for (var i = 0; i < names.Count; i++)
        {
            if (defined[names[i]] != places[i])
            {
                moved[defined[names[i]]] = places[i];
            }
        }
        if (moved.Count == 0)
        {
            return defined;
        }
        HashSet<FormKey> keywords = [.. places];
        var records = patch.EnumerateMajorRecords().Where(r => keywords.Contains(r.FormKey)).ToDictionary(r => r.FormKey);
        var ordered = new Dictionary<string, FormKey>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < names.Count; i++)
        {
            records[places[i]].EditorID = names[i];
            ordered[names[i]] = places[i];
        }
        patch.RemapLinks(moved);
        return ordered;
    }

    private static Func<int, ModKey> KeyOf(string name) => i => ModKey.FromFileName(i == 0 ? $"{name}.esp" : $"{name} {i + 1}.esp");

    private int LoadIndex(ModKey plugin) => _loadIndex.Value.GetValueOrDefault(plugin, int.MaxValue);

    // the highest ID a light plugin holds; null when the game has none
    private static uint? LightRange(IMod patch) => patch.CanBeSmallMaster ? FormID.SmallIdMask : null;

    // the lowest ID the project's own forms take; never 0, which some tools read as no form
    private uint Low() => ProjectRecords.First(release, ids?.LowerRange());

    // the records laid out, the project's own forms where the registry puts them
    private PartsLaid Lay(Built built, IReadOnlyList<PartRecord> records, Func<int, ModKey> keyOf, PluginLayout layout)
    {
        var registry = ids?.Registry() ?? IdRegistry.Empty;
        var placed = new Dictionary<FormKey, PartId>();
        foreach (var (local, key) in built.Created)
        {
            if (registry.Records.TryGetValue(local.ID, out var place))
            {
                placed[key] = place;
            }
        }
        foreach (var (editorId, key) in built.Defined)
        {
            if (registry.Keywords.TryGetValue(editorId, out var place))
            {
                placed[key] = place;
            }
        }
        return PluginParts.Lay(records, keyOf, Low(), LightRange(built.Patch), layout, LoadIndex, placed, registry.Taken);
    }

    // the built plugin as the layout spreads it, itself when it stays whole, with the places it gave forms the registry has none for
    private (List<IMod> Parts, IdRegistry Released) Parts(Built built, Func<int, ModKey> keyOf)
    {
        var records = _mutator.Records(built.Patch).ToList();
        var laid = Lay(built, Weigh(built, records), keyOf, _layout);
        var registry = ids?.Registry() ?? IdRegistry.Empty;
        var released = new IdRegistry(
            built.Created.Where(c => !registry.Records.ContainsKey(c.Key.ID) && laid.Places.ContainsKey(c.Value)).ToDictionary(c => c.Key.ID, c => laid.Places[c.Value]),
            built.Defined.Where(d => !registry.Keywords.ContainsKey(d.Key) && laid.Places.ContainsKey(d.Value)).ToDictionary(d => d.Key, d => laid.Places[d.Value], StringComparer.OrdinalIgnoreCase));
        if (laid.Parts.Count == 1 && laid.Moved.Count == 0)
        {
            Finish(built.Patch, built.Winners, laid.Parts[0].Light);
            return ([built.Patch], released);
        }
        var byKey = records.ToDictionary(r => r.Record.FormKey);
        var parts = new List<IMod>();
        foreach (var (part, index) in laid.Parts.Select((p, i) => (p, i)))
        {
            var mod = ModFactory.Activator(keyOf(index), release);
            foreach (var record in part.Records.Select(k => byKey[k]))
            {
                if (record.Record.FormKey.ModKey == built.Patch.ModKey)
                {
                    record.Duplicate(mod, laid.Moved.GetValueOrDefault(record.Record.FormKey, record.Record.FormKey));
                }
                else
                {
                    record.Override(mod);
                }
            }
            mod.RemapLinks(laid.Moved);
            mod.NextFormID = mod.EnumerateMajorRecords().Where(r => r.FormKey.ModKey == mod.ModKey).Select(r => r.FormKey.ID + 1).Append(mod.NextFormID).Max();
            Finish(mod, built.Winners, part.Light);
            parts.Add(mod);
        }
        return (parts, released);
    }

    private void Finish(IMod part, Dictionary<FormKey, ModKey> winners, bool light)
    {
        _mutator.SetMasters(part, Masters(part, part.EnumerateMajorRecords().Select(r => r.FormKey).Where(winners.ContainsKey).Select(k => winners[k])));
        part.IsSmallMaster = light;
        if (project is not null)
        {
            _mutator.SetHeader(part, ProjectStamp.Author, ProjectStamp.Description(project()));
        }
    }

    // what each record needs as masters, its parents and the version it overrides included
    private static List<PartRecord> Weigh(Built built, IEnumerable<PatchRecord> records)
    {
        var own = built.Patch.ModKey;
        var weighed = new List<PartRecord>();
        foreach (var record in records)
        {
            var masters = new HashSet<ModKey>();
            var links = new HashSet<FormKey>();
            foreach (var held in record.Parents.Prepend(record.Record))
            {
                foreach (var key in held.EnumerateFormLinks(iterateNestedRecords: false).Select(l => l.FormKey).Append(held.FormKey).Where(k => !k.IsNull))
                {
                    if (key.ModKey == own)
                    {
                        links.Add(key);
                    }
                    else if (key.ModKey != ProjectRecords.Plugin)
                    {
                        masters.Add(key.ModKey);
                    }
                }
                if (built.Winners.TryGetValue(held.FormKey, out var winner))
                {
                    masters.Add(winner);
                }
            }
            links.Remove(record.Record.FormKey);
            weighed.Add(new PartRecord(record.Record.FormKey, record.Record.FormKey.ModKey == own, masters, links));
        }
        return weighed;
    }

    // a created record keeps its ID in the plugin it is written to
    private static void Create(IMod patch, IRecordContext target, IMajorRecord record, Dictionary<FormKey, FormKey> created, List<Problem> problems)
    {
        if (patch.TryGetTopLevelGroup(record.GetType()) is not { } group)
        {
            problems.Add(new CannotCreate(target.FormKey, target.EditorId, target.RecordType));
            return;
        }
        created[target.FormKey] = group.DuplicateInAsNewUntypedRecord(record, new FormKey(patch.ModKey, target.FormKey.ID)).FormKey;
    }

    private static IEnumerable<FormKey> Links(IMod patch) => patch.EnumerateMajorRecords().SelectMany(r => r.EnumerateFormLinks().Select(l => l.FormKey));

    // an armor's addons take and lose the same slots, as runtime patchers change them
    private void Follow(RecordPatcher patcher, IRecordContext armor, IReadOnlyList<Edit> edits, IMod patch, Dictionary<FormKey, IMajorRecord> addons, Dictionary<FormKey, ModKey> winners)
    {
        var (added, removed) = patcher.SlotChange(armor, edits);
        if (resolve is null || added.Count + removed.Count == 0)
        {
            return;
        }
        foreach (var (key, found) in resolve([.. _mutator.Addons(armor.Record)]))
        {
            if (!addons.TryGetValue(key, out var addon))
            {
                addon = addons[key] = found.Record.DeepCopy();
                patch.TryGetTopLevelGroup(addon.GetType())!.AddUntyped(addon);
                winners[key] = found.Plugin;
            }
            var slots = (BipedSlotMask.Of(addon) ?? new HashSet<int>()).Union(added).Except(removed);
            _mutator.SetBipedSlots(addon, BipedSlotFlags.Of(slots));
        }
    }

    // what the records reference, plus each overridden record's winner so the patch sorts after it; never the project's own records
    private static IEnumerable<ModKey> Masters(IMod patch, IEnumerable<ModKey> winners) =>
        patch.EnumerateMajorRecords()
            .SelectMany(r => r.EnumerateFormLinks().Select(l => l.FormKey).Append(r.FormKey))
            .Where(k => !k.IsNull)
            .Select(k => k.ModKey)
            .Concat(winners)
            .Where(m => m != patch.ModKey && m != ProjectRecords.Plugin)
            .Distinct();
}
