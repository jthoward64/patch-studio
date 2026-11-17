// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.LoadOrder;

namespace PatchStudio.Core.Export;

/// <summary>Writes Edits as overrides in a plugin of their own.</summary>
/// <param name="release">The game the plugin is for.</param>
/// <param name="loadOrder">Orders the plugin's masters.</param>
/// <param name="language">The language names are written in.</param>
public sealed class EspWriter(GameRelease release, PluginLoadOrder loadOrder, Language language) : IWriter
{
    public const string Id = "esp";

    private readonly IRecordMutator _mutator = RecordMutators.For(release);

    public WriterInfo Info { get; } = new(Id, "Plugin", "An ESP overriding each changed record.");

    public bool CanExpress(Edit edit, IRecordContext target) => RecordPatcher.CanCarry(_mutator, edit, target);

    public WriteResult Write(WriteRequest request)
    {
        var fileName = request.Name + ".esp";
        var patch = ModFactory.Activator(ModKey.FromFileName(fileName), release);
        var patcher = new RecordPatcher(_mutator, new KeywordResolver(request.Modlist, editorId => _mutator.DefineKeyword(patch, editorId)));
        var problems = new List<string>();
        var winners = new HashSet<ModKey>();
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            if (!request.Records.TryGetValue(edits.Key, out var target))
            {
                problems.Add($"{edits.Key}: record not found");
                continue;
            }
            var record = patcher.Patch(target, [.. edits]);
            if (patch.TryGetTopLevelGroup(record.GetType()) is not { } group)
            {
                problems.Add($"{edits.Key}: {target.RecordType} records cannot be overridden from a plugin");
                continue;
            }
            group.AddUntyped(record);
            winners.Add(target.Plugin);
        }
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

    // what the records reference, plus each overridden record's winner so the patch sorts after it
    private static IEnumerable<ModKey> Masters(IMod patch, IEnumerable<ModKey> winners) =>
        patch.EnumerateMajorRecords()
            .SelectMany(r => r.EnumerateFormLinks().Select(l => l.FormKey).Append(r.FormKey))
            .Where(k => !k.IsNull)
            .Select(k => k.ModKey)
            .Concat(winners)
            .Where(m => m != patch.ModKey)
            .Distinct();
}
