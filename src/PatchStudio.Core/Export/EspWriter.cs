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
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Export;

/// <summary>Writes Edits as overrides in a plugin of their own.</summary>
/// <param name="release">The game the plugin is for.</param>
/// <param name="loadOrder">Orders the plugin's masters.</param>
/// <param name="language">The language names are written in.</param>
/// <param name="resolve">Finds records' winning versions, for the armor addons that follow an armor's biped slots; null leaves addons alone.</param>
/// <param name="open">Opens a plugin, for records that sit inside others such as cells; null leaves those unwritten.</param>
/// <param name="keywordIds">The ID a keyword no plugin defines takes, by editor ID; null gives each the plugin's next.</param>
public sealed class EspWriter(
    GameRelease release,
    PluginLoadOrder loadOrder,
    Language language,
    Func<IReadOnlyCollection<FormKey>, IReadOnlyDictionary<FormKey, ResolvedRecord>>? resolve = null,
    Func<ModKey, IModDisposeGetter>? open = null,
    Func<string, uint>? keywordIds = null)
    : IWriter
{
    public const string Id = "esp";

    private readonly IRecordMutator _mutator = RecordMutators.For(release);

    public WriterInfo Info { get; } = new(Id, "Plugin", "An ESP overriding each changed record.", CreatesRecords: true);

    public bool CanExpress(Edit edit, IRecordContext target) => RecordPatcher.CanCarry(_mutator, edit, target);

    public WriteResult Write(WriteRequest request)
    {
        var fileName = request.Name + ".esp";
        var patch = ModFactory.Activator(ModKey.FromFileName(fileName), release);
        // created records keep their project IDs, so records the export defines start past them
        patch.NextFormID = request.Records.Keys.Where(k => k.ModKey == ProjectRecords.Plugin).Select(k => k.ID + 1).Append(patch.NextFormID).Max();
        var patcher = new RecordPatcher(_mutator, new KeywordResolver(request.Modlist, editorId => _mutator.DefineKeyword(patch, editorId, keywordIds?.Invoke(editorId))), request.Modlist);
        var problems = new List<string>();
        var winners = new HashSet<ModKey>();
        var addons = new Dictionary<FormKey, IMajorRecord>();
        // each record the project created, with the FormKey it takes in this plugin
        var created = new Dictionary<FormKey, FormKey>();
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            if (!request.Records.TryGetValue(edits.Key, out var target))
            {
                problems.Add($"{edits.Key}: record not found");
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
            else if (open is not null)
            {
                using var winner = open(target.Plugin);
                var getter = LoquiRegistration.GetRegister(target.Record.GetType()).GetterType;
                patcher.Apply(_mutator.OverrideNested(patch, winner, target.FormKey, getter), target, [.. edits]);
            }
            else
            {
                problems.Add($"{edits.Key}: {target.RecordType} records cannot be overridden from a plugin");
                continue;
            }
            winners.Add(target.Plugin);
            Follow(patcher, target, [.. edits], patch, addons, winners);
        }
        // a created record a written one links to is written too, Edits of its own or not
        var unwritten = new HashSet<FormKey>();
        while (Links(patch).Where(k => k.ModKey == ProjectRecords.Plugin && !created.ContainsKey(k) && !unwritten.Contains(k)).ToList() is { Count: > 0 } linked)
        {
            foreach (var key in linked)
            {
                if (request.Records.TryGetValue(key, out var target))
                {
                    Create(patch, target, patcher.Patch(target, []), created, problems);
                }
                if (!created.ContainsKey(key))
                {
                    unwritten.Add(key);
                    problems.Add($"{key}: a record the project created, linked to but not found, so the link is cleared");
                }
            }
        }
        patch.RemapLinks(created.Concat(unwritten.Select(k => KeyValuePair.Create(k, FormKey.Null))).ToDictionary());
        _mutator.SetMasters(patch, Masters(patch, winners));

        Directory.CreateDirectory(request.OutputDirectory);
        if (Directory.Exists(Path.Combine(request.OutputDirectory, fileName)) && !ExportedMods.ClearWay(request.OutputDirectory, fileName))
        {
            return new WriteResult([], [$"{fileName} is a folder PatchStudio did not write; the plugin was not written."]);
        }
        patch.WriteToBinary(Path.Combine(request.OutputDirectory, fileName), new BinaryWriteParameters
        {
            MastersListContent = MastersListContentOption.NoCheck,
            MastersListOrdering = new MastersListOrderingByLoadOrder(loadOrder.Active.Select(p => p.ModKey)),
            TargetLanguageOverride = language,
        });
        return new WriteResult([fileName], problems);
    }

    // a created record keeps its ID in the plugin it is written to
    private static void Create(IMod patch, IRecordContext target, IMajorRecord record, Dictionary<FormKey, FormKey> created, List<string> problems)
    {
        if (patch.TryGetTopLevelGroup(record.GetType()) is not { } group)
        {
            problems.Add($"{target.FormKey}: {target.RecordType} records cannot be created in a plugin of their own");
            return;
        }
        created[target.FormKey] = group.DuplicateInAsNewUntypedRecord(record, new FormKey(patch.ModKey, target.FormKey.ID)).FormKey;
    }

    private static IEnumerable<FormKey> Links(IMod patch) => patch.EnumerateMajorRecords().SelectMany(r => r.EnumerateFormLinks().Select(l => l.FormKey));

    // an armor's addons take and lose the same slots, as runtime patchers change them
    private void Follow(RecordPatcher patcher, IRecordContext armor, IReadOnlyList<Edit> edits, IMod patch, Dictionary<FormKey, IMajorRecord> addons, HashSet<ModKey> winners)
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
                winners.Add(found.Plugin);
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
