// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>What SkyPatcher's installed item lines do to a record: keywords, name, fields and biped slots.</summary>
internal sealed class SkyPatcherRuntimeLayer(SkyPatcherConfig config, RuleFormat format) : IRuntimeLayer
{
    public RuntimeLayerInfo Info { get; } = new("SkyPatcher", RuleLayerChanges.Of(config.ChangesSlots), new RuntimeStage(ExtenderMessage.SkseDataLoaded, "SkyPatcher.dll"), "Changes SkyPatcher makes from the item INI files installed");

    public IReadOnlyList<string> Problems => config.Problems;

    // each line applies before the next, so a keyword one line adds counts for the lines after it
    public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
    {
        if (format.Types.GetValueOrDefault(record.RecordType) is not { } type || !SkyPatcherFilters.IsItemFolder(type.Folder))
        {
            return [];
        }
        var outcome = new RuleLineOutcome(record);
        foreach (var line in config.Lines(type.Folder).Where(l => l.Matches(record, outcome.Has)))
        {
            outcome.Apply(line.Source, line.Add, line.Remove, line.Name, line.Fields, line.SlotsAdd, line.SlotsRemove);
        }
        return [.. outcome.Edits()];
    }
}
